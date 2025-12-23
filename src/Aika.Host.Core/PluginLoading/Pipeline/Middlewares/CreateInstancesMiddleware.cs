namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Creates plugin instances (DI wiring and constructor activation) for loaded plugins.
/// </summary>
internal sealed class CreateInstancesMiddleware(PluginInstanceCreationOrchestrator orchestrator) : IPluginLoadingMiddleware
{
    private readonly PluginInstanceCreationOrchestrator _orchestrator = orchestrator;

    public string StageName => "CreateInstances";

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
            .CreateInstancesAsync(context.LoadingResult, context.BootstrapServices, context.CancellationToken)
            .ConfigureAwait(false);

        await next(context).ConfigureAwait(false);
    }
}


