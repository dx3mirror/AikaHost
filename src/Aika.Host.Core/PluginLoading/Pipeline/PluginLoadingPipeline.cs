using System.Diagnostics;

namespace Aika.Host.Core.PluginLoading.Pipeline;

/// <summary>
/// Executes registered plugin-loading middlewares in order.
/// Middleware order is the DI registration order of <see cref="IPluginLoadingMiddleware"/>.
/// </summary>
internal sealed class PluginLoadingPipeline(IEnumerable<IPluginLoadingMiddleware> middlewares, IEnumerable<IPluginLoadingObserver> observers)
{
    private readonly IReadOnlyList<IPluginLoadingMiddleware> _middlewares = middlewares?.ToArray()
        ?? throw new ArgumentNullException(nameof(middlewares));

    private readonly IReadOnlyList<IPluginLoadingObserver> _observers = observers?.ToArray()
        ?? throw new ArgumentNullException(nameof(observers));

    public Task ExecuteAsync(PluginLoadingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The base delegate is a no-op: it represents the end of the pipeline.
        PluginLoadingDelegate app = static _ => Task.CompletedTask;

        // Build invocation chain in reverse order so that middlewares execute in registration order.
        for (var i = _middlewares.Count - 1; i >= 0; i--)
        {
            var current = _middlewares[i];
            var next = app;
            app = ctx => InvokeStageAsync(current, ctx, next);
        }

        return app(context);
    }

    private Task InvokeStageAsync(IPluginLoadingMiddleware middleware, PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(middleware);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var stageName = middleware.StageName;
        foreach (var observer in _observers)
        {
            observer.OnStageStarted(stageName, context);
        }

        var sw = Stopwatch.StartNew();
        Exception? exception = null;

        return InvokeCoreAsync();

        async Task InvokeCoreAsync()
        {
            try
            {
                await middleware.InvokeAsync(context, next).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                exception = ex;
                throw;
            }
            finally
            {
                sw.Stop();
                foreach (var observer in _observers)
                {
                    observer.OnStageCompleted(stageName, context, sw.Elapsed, exception);
                }
            }
        }
    }
}


