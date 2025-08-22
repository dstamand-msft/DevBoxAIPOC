using Microsoft.Graph.Models;

namespace AgentWithFunctionTool.Services;

/// <summary>
/// Represents an exception that is thrown when multiple results are found for a user query in Microsoft Graph.
/// </summary>
/// <remarks>This exception is typically used to indicate that a query for a user in Microsoft Graph returned more
/// than one result, which may occur when the query is ambiguous or insufficiently specific.</remarks>
public class GraphUserMultipleResultsFoundException : Exception
{
    public UserCollectionResponse? UserResponse { get; set; }

    public GraphUserMultipleResultsFoundException(string message) : base(message)
    {
    }

    public GraphUserMultipleResultsFoundException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}