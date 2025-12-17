using Aika.Host.Core.Models;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginLoadFailStrategy
{
    Task HandleFailAsync(PluginsLoadingResult loadingResult, CancellationToken cancellationToken);
}
