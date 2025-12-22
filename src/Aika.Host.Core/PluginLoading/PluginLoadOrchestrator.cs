using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading;

internal class PluginLoadOrchestrator(
    ILogger<PluginLoadOrchestrator> logger,
    IPluginLoaderFactory loaderFactory)
{
    private readonly ILogger<PluginLoadOrchestrator> _logger = logger;
    private readonly IPluginLoaderFactory _loaderFactory = loaderFactory;

    public async Task<PluginsLoadingResult> LoadPluginsAsync(IReadOnlyCollection<InternalPluginManifest> manifests, CancellationToken cancellationToken)
    {
        var loaded = new List<LoadedPluginInfo>();
        var errors = new List<PluginLoadError>();

        var loadTasks = manifests.Select(async manifest =>
        {
            try
            {
                var loader = _loaderFactory.GetLoader(manifest);
                var loadingResult = await loader.LoadAsync(manifest, cancellationToken);

                lock (loaded)
                {
                    loaded.Add(loadingResult);
                }

                _logger.LogInformation("Plugin {Plugin} loaded successfully", manifest.FullId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load plugin {PluginId}", manifest.FullId);
                
                lock (errors)
                {
                    errors.Add(new PluginLoadError
                    {
                        Exception = ex,
                        Manifest = manifest
                    });
                }
            }
        }).ToArray();
        await Task.WhenAll(loadTasks);

        return new PluginsLoadingResult()
        {
            Errors = errors,
            SuccessfullLoaded = loaded
        };
    }
}