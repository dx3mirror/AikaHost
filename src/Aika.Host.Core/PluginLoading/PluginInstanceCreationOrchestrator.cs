using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading;

internal class PluginInstanceCreationOrchestrator(IPluginInstanceFactoryRegistry pluginInstanceFactoryRegistry, ILogger<PluginInstanceCreationOrchestrator> logger)
{
    private readonly IPluginInstanceFactoryRegistry _pluginFactoryRegistry = pluginInstanceFactoryRegistry;
    private readonly ILogger<PluginInstanceCreationOrchestrator> _logger = logger;

    public async Task<PluginsLoadingResult> CreateInstancesAsync(PluginsLoadingResult loadingResult, IServiceProvider bootstrapServices, CancellationToken cancellationToken)
    {
        var createInstanceTasks = loadingResult.SuccessfullLoaded.Select(async pluginInfo =>
        {
            try
            {
                var pluginInstance = await _pluginFactoryRegistry.CreateInstanceAsync(pluginInfo, bootstrapServices, cancellationToken);
                pluginInfo.PluginInstance = pluginInstance;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create instance for plugin: {PluginId}", pluginInfo.Manifest.Id);
                throw;
            }
        }).ToArray();

        await Task.WhenAll(createInstanceTasks);
        return loadingResult;
    }
}
