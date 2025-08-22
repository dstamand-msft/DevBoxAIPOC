namespace AgentWithFunctionTool.Services;

/// <summary>
/// Represents an exception that is thrown when a specified user cannot be found in the Microsoft Graph.
/// </summary>
/// <remarks>This exception is typically used to indicate that a user lookup operation in the Microsoft Graph API
/// has failed because the user does not exist or is inaccessible.</remarks>
public class GraphUserNotFoundException : Exception
{
    public GraphUserNotFoundException(string message) : base(message)
    {
    }

    public GraphUserNotFoundException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}