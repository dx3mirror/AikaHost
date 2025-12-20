using Aika.Host.Core.Models;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginRegistry
{
    IReadOnlyList<LoadedPluginInfo> GetAll();
    LoadedPluginInfo Get(string pluginId);
}
