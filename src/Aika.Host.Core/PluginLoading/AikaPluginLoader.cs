using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Exceptions;
using Aika.Host.Core.Models;
using Aika.Host.Core.PluginLoading.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Aika.Host.Core.PluginLoading;

public class AikaPluginLoader(IServiceProvider bootstrapServices, IServiceCollection serviceDescriptors)
{
    private readonly IServiceCollection _serviceDescriptors = serviceDescriptors;
    private readonly IPluginDependencyResolver _resolver = bootstrapServices.GetRequiredService<IPluginDependencyResolver>();
    private readonly IPluginLoadFailStrategy _failStrategy = bootstrapServices.GetRequiredService<IPluginLoadFailStrategy>();
    private readonly IManifestDiscovery _manifestDiscovery = bootstrapServices.GetRequiredService<IManifestDiscovery>();
    private readonly PluginLoadOrchestrator _loadOrchestrator = bootstrapServices.GetRequiredService<PluginLoadOrchestrator>();
    private readonly PluginInstanceCreationOrchestrator _instanceCreator = bootstrapServices.GetRequiredService<PluginInstanceCreationOrchestrator>();
    private readonly PluginInitiationOrchestrator _initiator = bootstrapServices.GetRequiredService<PluginInitiationOrchestrator>();
    private readonly AikaHostOptions _options = bootstrapServices.GetRequiredService<AikaHostOptions>();
    private readonly ILogger<AikaPluginLoader> _logger = bootstrapServices.GetRequiredService<ILoggerFactory>().CreateLogger<AikaPluginLoader>();

    public async Task LoadAikaPluginsAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting plugin loading from folder: {PluginFolder}", _options.PluginFolder);
        
        SharedContractsLoadContext.Instance.SetPluginsRootPath(_options.PluginFolder);
        
        var sw = Stopwatch.StartNew();

        var manifests = await _manifestDiscovery.LoadPluginManifestsAsync(_options.PluginFolder, cancellationToken);
        if (manifests.Count == 0)
        {
            _logger.LogWarning("No plugins found. Exit");
            throw new PluginLoadFailedException();
        }

        _logger.LogInformation("Discovered {ManifestCount} plugin manifests", manifests.Count);
        var resolved = _resolver.Resolve(manifests);
        if (resolved.Count == 0)
        {
            _logger.LogError("Failed to resolve plugin dependencies. Exiting.");
            throw new PluginLoadFailedException();
        }

        var loadResult = await _loadOrchestrator.LoadPluginsAsync(resolved, cancellationToken);
        if (loadResult.IsFailure)
        {
           await _failStrategy.HandleFailAsync(loadResult, cancellationToken);
        }

        loadResult = await _instanceCreator.CreateInstancesAsync(loadResult, bootstrapServices, cancellationToken);
        loadResult = await _initiator.InitAllPluginsAsync(loadResult, _serviceDescriptors, cancellationToken);

        sw.Stop();
        _logger.LogInformation("Successfully loaded and initialized {SuccessCount} plugins in {Elapsed:F2} ms", loadResult.SuccessfullLoaded.Count, sw.Elapsed.TotalMilliseconds);

        var pluginRegistry = new PluginRegistry(loadResult.SuccessfullLoaded);
        _serviceDescriptors.AddSingleton<IPluginRegistry>(pluginRegistry);
    }
}
