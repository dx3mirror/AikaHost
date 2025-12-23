namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Loads plugin assemblies (in-process) / starts processes (out-of-process) using orchestrator.
/// Stores the result in <see cref="PluginLoadingContext.LoadingResult"/>.
/// </summary>
internal sealed class LoadPluginsMiddleware(PluginLoadOrchestrator orchestrator) : IPluginLoadingMiddleware
{
    private readonly PluginLoadOrchestrator _orchestrator = orchestrator;

    public string StageName => "LoadPlugins";

    public async Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        var loadResult = await _orchestrator.LoadPluginsAsync(context.ResolvedManifests, context.CancellationToken).ConfigureAwait(false);
        context.LoadingResult = loadResult;

        await next(context).ConfigureAwait(false);
    }
}


