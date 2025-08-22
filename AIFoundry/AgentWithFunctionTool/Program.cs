using System.CommandLine;
using AgentWithFunctionTool.Services;

namespace AgentWithFunctionTool
{
    internal class Program
    {
        internal static async Task<int> Main(string[] args)
        {
            var rootCommand = new RootCommand("Lorem Ipsum");

            var azureAIFoundryCommand = new Command("aifoundry", "AI Foundry");

            var projectEndpointOption = new Option<string>("--project-endpoint")
            {
                Description = "The endpoint of the AI Project service.",
                Required = true,
                HelpName = "The AI Project endpoint, i.e. https://<resource_name>.services.ai.azure.com/api/projects/<project_name>",
            };

            var devCenterUrlOption = new Option<string>("--devcenter-url")
            {
                Description = "The Dev Center URL",
                Required = true
            };

            var modelDeploymentNameOption = new Option<string>("--model-deployment-name")
            {
                Description = "The name of the model deployment.",
                Required = true
            };

            var agentIdOption = new Option<string>("--agent-id")
            {
                Description = "The agent id of the agent to use if it is already created"
            };

            azureAIFoundryCommand.Options.Add(projectEndpointOption);
            azureAIFoundryCommand.Options.Add(devCenterUrlOption);
            azureAIFoundryCommand.Options.Add(modelDeploymentNameOption);
            azureAIFoundryCommand.Options.Add(agentIdOption);

            var semanticKernelCommand = new Command("sk", "Semantic Kernel");

            var azureOpenAiEndpointOption = new Option<string>("--azure-openai-endpoint")
            {
                Description = "The Azure OpenAI endpoint",
                Required = true
            };

            var azureOpenAiApiKeyOption = new Option<string>("--api-key")
            {
                Description = "The Azure OpenAI Api Key"
            };

            semanticKernelCommand.Options.Add(devCenterUrlOption);
            semanticKernelCommand.Options.Add(modelDeploymentNameOption);
            semanticKernelCommand.Options.Add(azureOpenAiEndpointOption);
            semanticKernelCommand.Options.Add(azureOpenAiApiKeyOption);

            rootCommand.Subcommands.Add(azureAIFoundryCommand);
            rootCommand.Subcommands.Add(semanticKernelCommand);

            var parseResult = rootCommand.Parse(args);

            if (parseResult.Errors.Count != 0)
            {
                foreach (var parseError in parseResult.Errors)
                {
                    await Console.Error.WriteLineAsync(parseError.Message);
                }

                Console.ReadKey();
                return -1;
            }

            var devCenterUrl = parseResult.GetRequiredValue(devCenterUrlOption);
            var modelDeploymentName = parseResult.GetRequiredValue(modelDeploymentNameOption);

            var subCommandName = parseResult.CommandResult.Command.Name;

            IAgent agent;
            Dictionary<string, object> agentRunOptions = new Dictionary<string, object>();
            switch (subCommandName)
            {
                case "aifoundry":
                {
                    var projectEndpoint = parseResult.GetRequiredValue(projectEndpointOption);
                    var agentId = parseResult.GetValue(agentIdOption);

                    agent = new AgentAIFoundry(new DevBoxService(),
                        new Uri(projectEndpoint),
                        new Uri(devCenterUrl),
                        modelDeploymentName,
                        agentId);
                    agentRunOptions.Add("deleteThread", false);
                    agentRunOptions.Add("deleteAgent", false);
                    break;
                }
                case "sk":
                {
                    var azureOpenAiEndpoint = parseResult.GetRequiredValue(azureOpenAiEndpointOption);
                    var azureOpenAiApiKey = parseResult.GetValue(azureOpenAiApiKeyOption);
                    agent = new AgentSemanticKernel(new Uri(azureOpenAiEndpoint), azureOpenAiApiKey, new Uri(devCenterUrl), modelDeploymentName);
                    break;
                }
                default:
                {
                    await Console.Error.WriteLineAsync($"Unknown command {subCommandName}");
                    Console.ReadKey();
                    return -1;
                }
            }

            try
            {
                string? prompt;
                do
                {
                    Console.Write($"{DateTime.Now:u} - Prompt > ");
                    prompt = Console.ReadLine();

                    if (prompt == "exit")
                    {
                        break;
                    }

                    await agent.RunAsync(prompt!, agentRunOptions);
                    prompt = null;
                } while (string.IsNullOrEmpty(prompt));
            }
            catch (Exception ex)
            {
                await Console.Out.WriteLineAsync(ex.ToString());
                await Console.Out.WriteLineAsync("Press any key to exit...");
                Console.ReadKey();
                return -1;
            }

            await Console.Out.WriteLineAsync("Press any key to exit...");
            Console.ReadKey();
            return 0;
        }
    }
}
