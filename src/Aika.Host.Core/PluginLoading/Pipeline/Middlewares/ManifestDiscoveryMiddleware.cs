using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Exceptions;

namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Discovers plugin manifests (<c>plugin.json</c>) under plugin folder.
/// </summary>
internal sealed class ManifestDiscoveryMiddleware(IManifestDiscovery discovery) : IPluginLoadingMiddleware
{
    private readonly IManifestDiscovery _discovery = discovery;

    public string StageName => "DiscoverManifests";

    public async Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(context.PluginFolder))
        {
            throw new InvalidOperationException("PluginFolder has not been set by previous middleware.");
        }

        var manifests = await _discovery.LoadPluginManifestsAsync(context.PluginFolder, context.CancellationToken).ConfigureAwait(false);
        context.Manifests = manifests;

        if (manifests.Count == 0)
        {
            throw new PluginLoadFailedException($"No plugins found in '{context.PluginFolder}'.");
        }

        await next(context).ConfigureAwait(false);
    }
}


