using Azure;
using Azure.Core;
using Azure.Developer.DevCenter;
using Azure.Developer.DevCenter.Models;
using Azure.Identity;
using Microsoft.Graph;
using Microsoft.Graph.Models;

namespace AgentWithFunctionTool.Services;

public class DevBoxService : IDevBoxService
{
    public async Task<ICollection<string>> GetPoolNamesAsync(Uri devCenterEndpoint, string projectName)
    {
        var poolNames = new List<string>();
        // see sdk ref: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/developer.devcenter-readme?view=azure-dotnet
        var devBoxesClient = new DevBoxesClient(devCenterEndpoint, new DefaultAzureCredential());
        await foreach (var pool in devBoxesClient.GetPoolsAsync(projectName))
        {
            poolNames.Add(pool.Name);
        }

        return poolNames;
    }

    public async Task CreateDevBoxAsync(Uri devCenterEndpoint, string userId, string projectName, string devboxName, string poolName)
    {
        string userObjectId;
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
                throw new GraphUserNotFoundException($"Failed to find the user with name or id {userId}");
            }

            if (userResponse.Value.Count > 1)
            {
                throw new GraphUserMultipleResultsFoundException($"Multiple users with name or id {userId} found.") { UserResponse = userResponse };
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

        var devBoxesClient = new DevBoxesClient(devCenterEndpoint, new DefaultAzureCredential(), options);
        await devBoxesClient.CreateDevBoxAsync(WaitUntil.Started, projectName, userObjectId, new DevBox(devboxName, poolName));
    }
}