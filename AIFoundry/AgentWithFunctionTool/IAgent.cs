namespace AgentWithFunctionTool;

public interface IAgent
{
    Task RunAsync(string prompt, IDictionary<string, object> options);
}