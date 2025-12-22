using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Exceptions;
using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.PluginLoading.PluginLoadFailStrategies;

internal class ThrowExceptionWhenLoadFailStrategy : IPluginLoadFailStrategy
{
    public Task HandleFailAsync(PluginsLoadingResult loadingResult, CancellationToken cancellationToken)
    {
        if (loadingResult.IsFailure)
        {
            throw new PluginLoadFailedException($"Failed to load {loadingResult.Errors.Count} plugin(s). Terminating");
        }

        return Task.CompletedTask;
    }
}
