using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginLoader
{
    PluginLoadType LoadType { get; }
    Task<LoadedPluginInfo> LoadAsync(InternalPluginManifest manifest, CancellationToken cancellationToken);
}
