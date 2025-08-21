using Azure;
using Azure.AI.Agents.Persistent;
using Azure.AI.Projects;
using Azure.Core;
using Azure.Core.Pipeline;
using Azure.Developer.DevCenter;
using Azure.Developer.DevCenter.Models;
using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using System.Text.Json;

namespace ConsoleApp;

public class Agent
{
    private readonly Uri _projectEndpoint;
    private readonly Uri _devCenterEndpoint;
    private readonly string _modelDeploymentName;
    private readonly string? _agentId;
    private PersistentAgentsClient _agentsClient;
    private PersistentAgent _agent;

    public Agent(Uri projectEndpoint,
                 Uri devCenterEndpoint,
                 string modelDeploymentDeploymentName,
                 string? agentId = null)
    {
        _projectEndpoint = projectEndpoint;
        _devCenterEndpoint = devCenterEndpoint;
        _modelDeploymentName = modelDeploymentDeploymentName;
        _agentId = agentId;
    }

    private PersistentAgentsClient GetManagementAgentsClient()
    {
        if (_agentsClient != null)
        {
            return _agentsClient;
        }

        var projectClient = new AIProjectClient(_projectEndpoint, new DefaultAzureCredential());
        _agentsClient = projectClient.GetPersistentAgentsClient();

        return _agentsClient;
    }

    private async Task<PersistentAgent> GetAgentAsync()
    {
        var managementAgentsClient = GetManagementAgentsClient();

        if (!string.IsNullOrWhiteSpace(_agentId))
        {
            _agent = await managementAgentsClient.Administration.GetAgentAsync(_agentId);
        }
        else
        {
            // Step 1: Create the tools definitions
            FunctionToolDefinition funcToolGetPoolNames = new(
                name: "GetPoolNames",
                description: "Get the pool names in a project.",
                parameters: BinaryData.FromObjectAsJson(
                    new
                    {
                        Type = "object",
                        Properties = new
                        {
                            project = new
                            {
                                Type = "string",
                                Description = "The project you want to look up",
                            }
                        },
                        Required = new[] { "project" }
                    },
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }
                )
            );

            // Azure Function Tools can be run only in Use the Enterprise Standard offering
            // see https://ai.azure.com/doc/azure/ai-foundry/agents/environment-setup
            // Step 1: Create the tools definitions
            FunctionToolDefinition funcToolCreateDevBox = new(
                name: "CreateDevBox",
                description: "Create a dev box in a pool in a project.",
                parameters: BinaryData.FromObjectAsJson(
                    new
                    {
                        Type = "object",
                        Properties = new
                        {
                            userId = new
                            {
                                Type = "string",
                                Description = "The name, email or objectId of the user to create the dev box for. Use 'me' to refer to the user running the agent."
                            },
                            name = new
                            {
                                Type = "string",
                                Description = "The dev box name"
                            },
                            project = new
                            {
                                Type = "string",
                                Description = "The project to create the dev box in"
                            },
                            pool = new
                            {
                                Type = "string",
                                Description = "The pool name to create the dev box in"
                            }
                        },
                        Required = new[] { "name", "project", "pool" }
                    },
                    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }
                )
            );

            var agentInstructions = @"
You are a helpful assistant to help users in managing their Microsoft Dev Box which gives developers self-service access to ready-to-code cloud workstations called dev boxes.
";
            var agentsClient = GetManagementAgentsClient();

            if (_agent == null)
            {
                // Step 2: Create an agent (or update)
                _agent = (await agentsClient.Administration.CreateAgentAsync(
                    model: _modelDeploymentName,
                    name: "Dev Box Assistant",
                    description: "A Microsoft Dev Box assistant that helps users manage various aspects in regards to Dev Box.",
                    instructions: agentInstructions,

                    tools: new List<ToolDefinition> { funcToolGetPoolNames, funcToolCreateDevBox }
                )).Value;
            }
        }

        return _agent;
    }

    public async Task RunAsync(string prompt, bool deleteThread = false, bool deleteAgent = false)
    {
        var agentsClient = GetManagementAgentsClient();
        var agent = await GetAgentAsync();

        // Step 3: Create a thread
        PersistentAgentThread thread = (await agentsClient.Threads.CreateThreadAsync()).Value;

        // Step 4: Add a message to a thread
        await agentsClient.Messages.CreateMessageAsync(thread.Id, MessageRole.User, prompt);

        // Step 5: Run the agent
        ThreadRun run = (await agentsClient.Runs.CreateRunAsync(
            thread.Id,
            agent.Id)).Value;
            //additionalInstructions: "Please address the user as Jane Doe. The user has a premium account.");
        do
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            run = await agentsClient.Runs.GetRunAsync(thread.Id, run.Id);

            // Handle tool calling when RequiredAction occurs ---
            if (run.Status != RunStatus.RequiresAction || run.RequiredAction is not SubmitToolOutputsAction requiredAction)
            {
                continue;
            }

            var outputs = new List<ToolOutput>();

            foreach (var toolCall in requiredAction.ToolCalls)
            {
                if (toolCall is not RequiredFunctionToolCall fn)
                {
                    continue;
                }

                using (var doc = JsonDocument.Parse(fn.Arguments))
                {
                    var projectName = doc.RootElement.GetProperty("project").GetString()!;
                    string result;
                    switch (fn.Name)
                    {
                        case "GetPoolNames":
                            result = await GetPoolNamesAsync(projectName);
                            break;
                        case "CreateDevBox":
                            var userId = doc.RootElement.GetProperty("userId").GetString()!;
                            var devboxName = doc.RootElement.GetProperty("name").GetString()!;
                            var poolName = doc.RootElement.GetProperty("pool").GetString()!;
                            result = await CreateDevBoxAsync(userId, projectName, devboxName, poolName);
                            break;
                        default:
                            throw new NotImplementedException($"{fn.Name} is not implemented");
                    }

                    // Package result for the assistant
                    outputs.Add(new ToolOutput(fn, result));
                }
            }

            // Submit tool outputs so the run can continue
            run = await agentsClient.Runs.SubmitToolOutputsToRunAsync(thread.Id, run.Id, outputs);
        }
        while (run.Status == RunStatus.Queued || run.Status == RunStatus.InProgress || run.Status == RunStatus.RequiresAction);

        AsyncPageable<PersistentThreadMessage> messages = agentsClient.Messages.GetMessagesAsync(threadId: thread.Id, order: ListSortOrder.Ascending);

        await foreach (PersistentThreadMessage threadMessage in messages)
        {
            await Console.Out.WriteAsync($"{threadMessage.CreatedAt:yyyy-MM-dd HH:mm:ss} - {threadMessage.Role,10}: ");
            foreach (MessageContent contentItem in threadMessage.ContentItems)
            {
                switch (contentItem)
                {
                    case MessageTextContent textItem:
                        await Console.Out.WriteAsync(textItem.Text);
                        break;
                    case MessageImageFileContent imageFileItem:
                        await Console.Out.WriteAsync($"<image from ID: {imageFileItem.FileId}");
                        break;
                }

                await Console.Out.WriteLineAsync();
            }
        }

        if (deleteThread)
        {
            await agentsClient.Threads.DeleteThreadAsync(threadId: thread.Id);
        }

        if (deleteAgent)
        {
            await agentsClient.Administration.DeleteAgentAsync(agentId: agent.Id);
        }
    }

    private async Task<string> CreateDevBoxAsync(string userId, string projectName, string devboxName, string poolName)
    {
        string userObjectId;
        var userObj = new { Name = userId };
        if (userId != "me")
        {
            var graphClient = new GraphServiceClient(new DefaultAzureCredential());
            UserCollectionResponse? userResponse;
            // Get the user from Graph using its full name or object Id
            if (Guid.TryParse(userId, out var uObjId))
            {
                userResponse = await graphClient.Users.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Filter = $"id eq '{uObjId}'";
                    requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
                });
            }
            else
            {
                userResponse = await graphClient.Users.GetAsync(requestConfiguration =>
                {
                    requestConfiguration.QueryParameters.Search = $"\"displayName:{userId}\"";
                    requestConfiguration.Headers.Add("ConsistencyLevel", "eventual");
                });
            }


            if (userResponse?.Value == null || userResponse.Value.Count == 0)
            {
                return JsonSerializer.Serialize(new { result = "Failed", Error = $"Failed to find the user with name or id {userId}" });
            }

            if (userResponse.Value.Count > 1)
            {
                var users = userResponse.Value.Select(u => new { u.DisplayName, u.Id }).ToList();
                return JsonSerializer.Serialize(new
                {
                    result = "Failed", error = $"Multiple users with name or id {userId} found. Please specify",
                    users = users
                });
            }

            userObjectId = userResponse.Value.First().Id!;
        }
        else
        {
            userObjectId = "me";
        }

        // process the ask
        // see sdk ref: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/developer.devcenter-readme?view=azure-dotnet
        var options = new DevCenterClientOptions();
        options.AddPolicy(new ApiVersionSelectorPolicy("2025-07-01-preview"), HttpPipelinePosition.PerCall);

        var devBoxesClient = new DevBoxesClient(_devCenterEndpoint, new DefaultAzureCredential(), options);
        await devBoxesClient.CreateDevBoxAsync(WaitUntil.Started, projectName, userObjectId, new DevBox(devboxName, poolName));

        var output = $"Dev Box '{devboxName}' has been created in pool '{poolName}' for user '{userObj}' in project '{projectName}'";
        await Console.Out.WriteLineAsync(output);
        return JsonSerializer.Serialize(new { DevBoxName = devboxName, PoolName = poolName, user = userObj, project = projectName, result = "Created" });
    }

    private async Task<string> GetPoolNamesAsync(string? projectName)
    {
        var poolNames = new List<string>();
        // see sdk ref: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/developer.devcenter-readme?view=azure-dotnet
        var devBoxesClient = new DevBoxesClient(_devCenterEndpoint, new DefaultAzureCredential());
        await foreach (var pool in devBoxesClient.GetPoolsAsync(projectName))
        {
            poolNames.Add(pool.Name);
        }

        await Console.Out.WriteLineAsync($"Fetched {poolNames.Count} pools");

        return JsonSerializer.Serialize(new { poolNames = poolNames });
    }
}