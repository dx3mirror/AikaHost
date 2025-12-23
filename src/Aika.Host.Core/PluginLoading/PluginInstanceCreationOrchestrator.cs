using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading;

internal class PluginInstanceCreationOrchestrator(IPluginInstanceFactoryRegistry pluginInstanceFactoryRegistry, ILogger<PluginInstanceCreationOrchestrator> logger)
{
    private readonly IPluginInstanceFactoryRegistry _pluginFactoryRegistry = pluginInstanceFactoryRegistry;
    private readonly ILogger<PluginInstanceCreationOrchestrator> _logger = logger;

    public async Task<PluginsLoadingResult> CreateInstancesAsync(PluginsLoadingResult loadingResult, IServiceProvider bootstrapServices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(loadingResult);
        ArgumentNullException.ThrowIfNull(bootstrapServices);

        cancellationToken.ThrowIfCancellationRequested();

        var plugins = loadingResult.SuccessfullLoaded;
        if (plugins.Count == 0)
        {
            return loadingResult;
        }

        var tasks = new Task[plugins.Count];
        for (var i = 0; i < plugins.Count; i++)
        {
            tasks[i] = CreateInstanceForPluginAsync(plugins[i], bootstrapServices, cancellationToken);
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return loadingResult;
    }

    private async Task CreateInstanceForPluginAsync(LoadedPluginInfo pluginInfo, IServiceProvider bootstrapServices, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pluginInfo);
        ArgumentNullException.ThrowIfNull(bootstrapServices);

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            // Load stage produced LoadedPluginInfo; ensure we move it forward in the state machine.
            pluginInfo.PluginState = PluginState.Loaded;

            var pluginInstance = await _pluginFactoryRegistry
                .CreateInstanceAsync(pluginInfo, bootstrapServices, cancellationToken)
                .ConfigureAwait(false);

            pluginInfo.PluginInstance = pluginInstance;

            _logger.LogInformation(
                "Plugin instance created: {PluginId}. State={State}",
                pluginInfo.Manifest.FullId,
                pluginInfo.PluginState);
        }
        catch (OperationCanceledException)
        {
            pluginInfo.PluginState = PluginState.Failed;
            throw;
        }
        catch (Exception ex)
        {
            pluginInfo.PluginState = PluginState.Failed;

            _logger.LogError(
                ex,
                "Failed to create plugin instance. PluginId={PluginId}, FullId={FullId}",
                pluginInfo.Manifest.Id,
                pluginInfo.Manifest.FullId);

            throw;
        }
    }
}
