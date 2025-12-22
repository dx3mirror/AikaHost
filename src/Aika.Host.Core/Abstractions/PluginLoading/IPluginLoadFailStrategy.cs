using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginLoadFailStrategy
{
    Task HandleFailAsync(PluginsLoadingResult loadingResult, CancellationToken cancellationToken);
}
