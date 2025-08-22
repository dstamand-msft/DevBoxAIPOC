using AgentWithFunctionTool.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using System.ComponentModel;

namespace AgentWithFunctionTool.SKPlugins;

/// <summary>
/// A plugin for managing Dev Box operations within the Semantic Kernel framework.
/// </summary>
public class DevBoxPlugin
{
    private readonly ILogger<DevBoxPlugin> _logger;
    private readonly DevBoxPluginOptions _options;
    private readonly IDevBoxService _devBoxService;

    public DevBoxPlugin(ILogger<DevBoxPlugin> logger, IOptions<DevBoxPluginOptions> options, IDevBoxService devBoxService)
    {
        _logger = logger;
        _options = options.Value;
        _devBoxService = devBoxService;
    }

    [KernelFunction, Description("Retrieves the pool names in a project.")]
    public async Task<ICollection<string>> GetPoolNamesAsync(string projectName)
    {
        var poolNames = await _devBoxService.GetPoolNamesAsync(_options.DevCenterEndpoint, projectName);

        _logger.LogInformation("Retrieved {numberOfPools} pools in project {projectName}", poolNames.Count, projectName);

        return poolNames;
    }

    [KernelFunction, Description("Creates a dev box for a user, in the specified project and pool. The user can be me, a name or a guid representing the user's object Id.")]
    public async Task CreateDevBoxAsync(string userId, string projectName, string devboxName, string poolName)
    {
        await _devBoxService.CreateDevBoxAsync(_options.DevCenterEndpoint, userId, projectName, devboxName, poolName);
    }
};