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
        _logger.LogInformation("Start plugin initialization process..");

        var semaphore = new SemaphoreSlim(Environment.ProcessorCount);
        var serviceCollections = new ConcurrentBag<IServiceCollection>();
        var initTasks = loadedResult.SuccessfullLoaded.Select(async pluginInfo =>
        {
            try
            {
                await semaphore.WaitAsync(cancellationToken);
                pluginInfo.PluginState = PluginState.Initializing;

                var serviceCollection = new ServiceCollection();
                await pluginInfo.PluginInstance.InitAsync(
                    serviceCollection,
                    _handlerRegistrator,
                    pluginInfo.PluginAssembly,
                    cancellationToken
                );

                pluginInfo.PluginState = PluginState.Initialized;
                serviceCollections.Add(serviceCollection);
            }
            finally
            {
                semaphore.Release();
            }
        }).ToArray();
        await Task.WhenAll(initTasks);

        foreach (var serviceCollectin in serviceCollections)
        {
            foreach (var serviceDescriptor in serviceCollectin)
            {
                services.Add(serviceDescriptor);
            }
        }

        return loadedResult;
    }
}
