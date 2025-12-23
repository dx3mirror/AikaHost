using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Aika.Host.Core.PluginLoading;

internal class PluginInitiationOrchestrator(ILogger<PluginInitiationOrchestrator> logger, IHandlerRegistrator handlerRegistrator)
{
    private readonly IHandlerRegistrator _handlerRegistrator = handlerRegistrator;
    private readonly ILogger<PluginInitiationOrchestrator> _logger = logger;

    public async Task<PluginsLoadingResult> InitAllPluginsAsync(
       PluginsLoadingResult loadedResult,
       IServiceCollection services,
       CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Starting plugin initialization. Count = {PluginCount}",
            loadedResult.SuccessfullLoaded.Count);

        var descriptors = new ConcurrentQueue<ServiceDescriptor>();

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount),
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(
            loadedResult.SuccessfullLoaded,
            parallelOptions,
            async (pluginInfo, ct) =>
            {
                try
                {
                    pluginInfo.PluginState = PluginState.Initializing;
                    _logger.LogInformation("Initializing plugin {PluginId}. State={State}", pluginInfo.Manifest.FullId, pluginInfo.PluginState);

                    var localServices = new ServiceCollection();

                    await pluginInfo.PluginInstance.InitAsync(
                        localServices,
                        _handlerRegistrator,
                        pluginInfo.PluginAssembly,
                        ct).ConfigureAwait(false);

                    pluginInfo.PluginState = PluginState.Initialized;
                    _logger.LogInformation("Plugin initialized: {PluginId}. State={State}", pluginInfo.Manifest.FullId, pluginInfo.PluginState);

                    foreach (var descriptor in localServices)
                    {
                        descriptors.Enqueue(descriptor);
                    }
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
                        "Error initializing plugin {PluginName}",
                        pluginInfo.PluginAssembly.FullName);
                }
            }).ConfigureAwait(false);

        while (descriptors.TryDequeue(out var descriptor))
        {
            services.Add(descriptor);
        }

        _logger.LogInformation(
            "Plugin initialization finished. Successfully initialized: {SuccessCount}",
            loadedResult.SuccessfullLoaded.Count(p => p.PluginState == PluginState.Initialized));

        return loadedResult;
    }
}
