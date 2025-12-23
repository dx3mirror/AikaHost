namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Calls plugin <c>InitAsync</c> and collects service registrations into the host service collection.
/// </summary>
internal sealed class InitPluginsMiddleware(PluginInitiationOrchestrator orchestrator) : IPluginLoadingMiddleware
{
    private readonly PluginInitiationOrchestrator _orchestrator = orchestrator;

    public string StageName => "InitPlugins";

    public async Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        if (context.LoadingResult is null)
        {
            throw new InvalidOperationException("LoadingResult has not been set by previous middleware.");
        }

        context.LoadingResult = await _orchestrator
            .InitAllPluginsAsync(context.LoadingResult, context.ServiceDescriptors, context.CancellationToken)
            .ConfigureAwait(false);

        await next(context).ConfigureAwait(false);
    }
}


