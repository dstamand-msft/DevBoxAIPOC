using System.CommandLine;

namespace ConsoleApp
{
    internal class Program
    {
        internal static async Task<int> Main(string[] args)
        {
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

            var rootCommand = new RootCommand("Lorem Ipsum");
            rootCommand.Options.Add(projectEndpointOption);
            rootCommand.Options.Add(devCenterUrlOption);
            rootCommand.Options.Add(modelDeploymentNameOption);
            rootCommand.Options.Add(agentIdOption);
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

            var projectEndpoint = parseResult.GetRequiredValue(projectEndpointOption);
            var devCenterUrl = parseResult.GetRequiredValue(devCenterUrlOption);
            var modelDeploymentName = parseResult.GetRequiredValue(modelDeploymentNameOption);
            var agentId = parseResult.GetValue(agentIdOption);

            var agent = new Agent(new Uri(projectEndpoint),
                                   new Uri(devCenterUrl),
                                   modelDeploymentName,
                                   agentId);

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

                    await agent.RunAsync(prompt!);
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
