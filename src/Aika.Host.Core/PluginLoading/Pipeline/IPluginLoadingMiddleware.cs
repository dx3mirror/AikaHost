namespace Aika.Host.Core.PluginLoading.Pipeline;

/// <summary>
/// A single stage in plugin-loading pipeline.
/// Stages are executed in the order they are registered in DI.
/// </summary>
internal interface IPluginLoadingMiddleware
{
    /// <summary>
    /// Human-readable stage name used by observers/logging.
    /// </summary>
    string StageName { get; }

    /// <summary>
    /// Executes the stage and optionally calls <paramref name="next"/> to continue the pipeline.
    /// </summary>
    Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next);
}


