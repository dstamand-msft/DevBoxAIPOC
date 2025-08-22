namespace AgentWithFunctionTool.Services;

public interface IDevBoxService
{
    /// <summary>
    /// Retrieves the names of all pools associated with the specified project.
    /// </summary>
    /// <remarks>This method is intended for scenarios where pool names need to be retrieved for a specific
    /// project. Ensure that the project name provided is valid and corresponds to an existing project in the
    /// system.</remarks>
    /// <param name="devCenterEndpoint">The dev center endpoint in the form of https://{resource_name}.{region}.devcenter.azure.com</param>
    /// <param name="projectName">The name of the project for which to retrieve pool names. Cannot be null or empty.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a collection of strings, where each
    /// string is the name of a pool associated with the specified project. Returns an empty collection if no pools are
    /// found for the project.</returns>
    Task<ICollection<string>> GetPoolNamesAsync(Uri devCenterEndpoint, string projectName);

    /// <summary>
    /// Creates a new Dev Box for the specified user and project.
    /// </summary>
    /// <remarks>This method provisions a new DevBox using the specified resource pool and associates it with
    /// the given user and project. Ensure that the <paramref name="devboxName"/> is unique within the project to avoid
    /// conflicts.</remarks>
    /// <param name="devCenterEndpoint">The dev center endpoint in the form of https://{resource_name}.{region}.devcenter.azure.com</param>
    /// <param name="userId">The unique identifier of the user for whom the DevBox is being created. Cannot be null or empty.</param>
    /// <param name="projectName">The name of the project associated with the DevBox. Cannot be null or empty.</param>
    /// <param name="devboxName">The name to assign to the new DevBox. Must be unique within the specified project. Cannot be null or empty.</param>
    /// <param name="poolName">The name of the resource pool to use for provisioning the DevBox. Cannot be null or empty.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task CreateDevBoxAsync(Uri devCenterEndpoint, string userId, string projectName, string devboxName, string poolName);
}