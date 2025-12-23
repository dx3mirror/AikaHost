using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Aika.Host.Core.PluginLoading;

internal class PluginLoadOrchestrator(
    ILogger<PluginLoadOrchestrator> logger,
    IPluginLoaderFactory loaderFactory)
{
    private readonly ILogger<PluginLoadOrchestrator> _logger = logger;
    private readonly IPluginLoaderFactory _loaderFactory = loaderFactory;

    public async Task<PluginsLoadingResult> LoadPluginsAsync(IReadOnlyCollection<InternalPluginManifest> manifests, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifests);
        cancellationToken.ThrowIfCancellationRequested();

        if (manifests.Count == 0)
        {
            return new PluginsLoadingResult
            {
                Errors = [],
                SuccessfullLoaded = []
            };
        }

        var loaded = new ConcurrentBag<LoadedPluginInfo>();
        var errors = new ConcurrentBag<PluginLoadError>();

        var tasks = manifests.Select(manifest => LoadSinglePluginAsync(manifest, loaded, errors, cancellationToken)).ToArray();
        await Task.WhenAll(tasks).ConfigureAwait(false);

        return new PluginsLoadingResult
        {
            Errors = [.. errors],
            SuccessfullLoaded = [.. loaded]
        };
    }

    private async Task LoadSinglePluginAsync(
        InternalPluginManifest manifest,
        ConcurrentBag<LoadedPluginInfo> loaded,
        ConcurrentBag<PluginLoadError> errors,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var loader = _loaderFactory.GetLoader(manifest);
            var loadedPlugin = await loader.LoadAsync(manifest, cancellationToken).ConfigureAwait(false);

            loaded.Add(loadedPlugin);
            _logger.LogInformation("Plugin {PluginId} loaded successfully", manifest.FullId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancellation is a control-flow signal: propagate to stop the whole loading stage.
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load plugin {PluginId}", manifest.FullId);

            errors.Add(new PluginLoadError
            {
                Exception = ex,
                Manifest = manifest
            });
        }
    }
}