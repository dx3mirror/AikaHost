namespace Aika.Host.Core.PluginLoading.Pipeline;

/// <summary>
/// Observer for plugin-loading pipeline stage lifecycle.
/// Use it for logging, metrics, tracing, auditing, etc.
/// </summary>
internal interface IPluginLoadingObserver
{
    /// <summary>
    /// Called before a stage is executed.
    /// </summary>
    void OnStageStarted(string stageName, PluginLoadingContext context);

    /// <summary>
    /// Called after a stage completes (successfully or with exception).
    /// </summary>
    void OnStageCompleted(string stageName, PluginLoadingContext context, TimeSpan elapsed, Exception? exception);
}


