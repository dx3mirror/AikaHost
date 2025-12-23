using Aika.Host.Core.Abstractions.PluginLoading;

namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Applies configured failure strategy when plugin load stage produced errors.
/// </summary>
internal sealed class FailStrategyMiddleware(IPluginLoadFailStrategy failStrategy) : IPluginLoadingMiddleware
{
    private readonly IPluginLoadFailStrategy _failStrategy = failStrategy;

    public string StageName => "HandleLoadFailures";

    public async Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        if (context.LoadingResult is null)
        {
            throw new InvalidOperationException("LoadingResult has not been set by previous middleware.");
        }

        if (context.LoadingResult.IsFailure)
        {
            await _failStrategy.HandleFailAsync(context.LoadingResult, context.CancellationToken).ConfigureAwait(false);
        }

        await next(context).ConfigureAwait(false);
    }
}


