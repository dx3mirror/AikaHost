using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading.Pipeline;

/// <summary>
/// Default pipeline observer that logs stage start/end and execution time.
/// </summary>
internal sealed class LoggingPluginLoadingObserver(ILogger<LoggingPluginLoadingObserver> logger) : IPluginLoadingObserver
{
    private readonly ILogger<LoggingPluginLoadingObserver> _logger = logger;

    public void OnStageStarted(string stageName, PluginLoadingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(stageName))
        {
            stageName = "<unknown>";
        }

        _logger.LogInformation("PluginLoading stage started: {Stage}", stageName);
    }

    public void OnStageCompleted(string stageName, PluginLoadingContext context, TimeSpan elapsed, Exception? exception)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(stageName))
        {
            stageName = "<unknown>";
        }

        if (exception is null)
        {
            _logger.LogInformation(
                "PluginLoading stage completed: {Stage} ({Elapsed:F2} ms). {Summary}",
                stageName,
                elapsed.TotalMilliseconds,
                BuildStageSummary(stageName, context));
            return;
        }

        _logger.LogError(exception, "PluginLoading stage failed: {Stage} ({Elapsed:F2} ms)", stageName, elapsed.TotalMilliseconds);
    }

    private static string BuildStageSummary(string stageName, PluginLoadingContext context)
    {
        if (string.Equals(stageName, "ValidatePluginFolder", StringComparison.Ordinal))
        {
            return $"PluginFolder='{context.PluginFolder ?? "<null>"}'";
        }

        if (string.Equals(stageName, "DiscoverManifests", StringComparison.Ordinal))
        {
            return $"Manifests={context.Manifests.Count}";
        }

        if (string.Equals(stageName, "ResolveDependencies", StringComparison.Ordinal))
        {
            return $"Resolved={context.ResolvedManifests.Count}";
        }

        if (string.Equals(stageName, "LoadPlugins", StringComparison.Ordinal))
        {
            var success = context.LoadingResult?.SuccessfullLoaded.Count ?? 0;
            var errors = context.LoadingResult?.Errors.Count ?? 0;
            return $"Loaded={success}, Errors={errors}";
        }

        if (string.Equals(stageName, "CreateInstances", StringComparison.Ordinal))
        {
            var success = context.LoadingResult?.SuccessfullLoaded.Count ?? 0;
            return $"InstancesCreatedFor={success}";
        }

        if (string.Equals(stageName, "InitPlugins", StringComparison.Ordinal))
        {
            var success = context.LoadingResult?.SuccessfullLoaded.Count ?? 0;
            return $"InitAttemptedFor={success}";
        }

        if (string.Equals(stageName, "RegisterPluginRegistry", StringComparison.Ordinal))
        {
            var success = context.LoadingResult?.SuccessfullLoaded.Count ?? 0;
            return $"RegistryPlugins={success}";
        }

        return string.Empty;
    }
}


