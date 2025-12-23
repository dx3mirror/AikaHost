using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Exceptions;

namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Filters manifests by host-compatibility and validates dependency constraints.
/// The result is stored in <see cref="PluginLoadingContext.ResolvedManifests"/>.
/// </summary>
internal sealed class DependencyResolutionMiddleware(IPluginDependencyResolver resolver) : IPluginLoadingMiddleware
{
    private readonly IPluginDependencyResolver _resolver = resolver;

    public string StageName => "ResolveDependencies";

    public async Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        var resolved = _resolver.Resolve(context.Manifests);
        context.ResolvedManifests = resolved;

        if (resolved.Count == 0)
        {
            throw new PluginLoadFailedException("Failed to resolve plugin dependencies.");
        }

        await next(context).ConfigureAwait(false);
    }
}


