using AgentWithFunctionTool.Services;
using AgentWithFunctionTool.SKPlugins;
using Azure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace AgentWithFunctionTool;

public class AgentSemanticKernel : IAgent
{
    private readonly Uri _azureOpenAiEndpoint;
    private readonly string? _azureOpenAiApiKey;
    private readonly Uri _devCenterEndpoint;
    private readonly string _modelName;

    private Kernel? _kernel;
    private readonly ChatHistory _chatHistory = new ChatHistory();

    public AgentSemanticKernel(Uri azureOpenAiEndpoint,
                               string? azureOpenAiApiKey,
                               Uri devCenterEndpoint,
                               string modelName)
    {
        _azureOpenAiEndpoint = azureOpenAiEndpoint;
        _azureOpenAiApiKey = azureOpenAiApiKey;
        _devCenterEndpoint = devCenterEndpoint;
        _modelName = modelName;
    }

    private Kernel Initialize()
    {
        if (_kernel != null)
        {
            return _kernel;
        }

        var kernelBuilder = Kernel.CreateBuilder();

        if (!string.IsNullOrWhiteSpace(_azureOpenAiApiKey))
        {
            kernelBuilder.AddAzureOpenAIChatCompletion(_modelName, _azureOpenAiEndpoint.ToString(), _azureOpenAiApiKey);
        }
        else
        {
            kernelBuilder.AddAzureOpenAIChatCompletion(_modelName, _azureOpenAiEndpoint.ToString(), new DefaultAzureCredential());
        }

        kernelBuilder.Services.AddOptions().Configure<DevBoxPluginOptions>(options =>
        {
            options.DevCenterEndpoint = _devCenterEndpoint;
        });

        kernelBuilder.Services.AddScoped<IDevBoxService, DevBoxService>();

        kernelBuilder.Services.AddLogging(loggingBuilder => loggingBuilder.AddConsole().SetMinimumLevel(LogLevel.Information));
        kernelBuilder.Plugins.AddFromType<DevBoxPlugin>();

        _kernel = kernelBuilder.Build();

        return _kernel;
    }

    public async Task RunAsync(string prompt, IDictionary<string, object> options)
    {
        var kernel = Initialize();

        // Get chat completion service
        var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();

        // Enable auto function calling
        OpenAIPromptExecutionSettings openAiPromptExecutionSettings = new()
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };

        _chatHistory.AddUserMessage(prompt);
        var chatResult = await chatCompletionService.GetChatMessageContentAsync(_chatHistory, openAiPromptExecutionSettings, kernel);
        await Console.Out.WriteLineAsync(chatResult.ToString());
    }

    public void ClearHistory()
    {
        _chatHistory.Clear();
    }
}