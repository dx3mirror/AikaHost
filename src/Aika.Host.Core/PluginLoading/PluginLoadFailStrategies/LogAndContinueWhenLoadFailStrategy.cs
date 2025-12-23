using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading.PluginLoadFailStrategies;

/// <summary>
/// Non-fatal strategy: logs plugin load errors and continues startup.
/// Useful for best-effort environments.
/// </summary>
internal sealed class LogAndContinueWhenLoadFailStrategy(ILogger<LogAndContinueWhenLoadFailStrategy> logger) : IPluginLoadFailStrategy
{
    private readonly ILogger<LogAndContinueWhenLoadFailStrategy> _logger = logger;

    public Task HandleFailAsync(PluginsLoadingResult loadingResult, CancellationToken cancellationToken)
    {
        if (loadingResult.IsFailure)
        {
            foreach (var error in loadingResult.Errors)
            {
                _logger.LogError(error.Exception, "Plugin load failed: {PluginId}", error.Manifest.FullId);
            }

            _logger.LogWarning("Continuing startup despite {Count} plugin load error(s).", loadingResult.Errors.Count);
        }

        return Task.CompletedTask;
    }
}


