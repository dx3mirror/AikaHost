using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Extensions;
using Aika.Host.Core.Models.PluginLoading;
using System.Collections.Concurrent;

namespace Aika.Host.Core.PluginLoading;

internal class PluginRegistry : IPluginRegistry
{
    private readonly ConcurrentDictionary<string, LoadedPluginInfo> _loadedPlugins = [];

    public PluginRegistry(IReadOnlyList<LoadedPluginInfo> loadedPlugins)
    {
        foreach (var plugin in loadedPlugins)
        {
            _loadedPlugins.TryAdd(plugin.Manifest.Id, plugin);
        }
    }

    public LoadedPluginInfo Get(string pluginId)
    {
        int attempts = 0;
        while (attempts < 20)
        {
            if (_loadedPlugins.TryGetValue(pluginId, out var plugin))
                return plugin;

            attempts++;
        }

        throw new InvalidOperationException($"Failed to get plugin by id {pluginId}");
    }

    public IReadOnlyList<LoadedPluginInfo> GetAll()
    {
        var snapshot = _loadedPlugins.ToArray();
        var plugins = new LoadedPluginInfo[snapshot.Length];

        foreach (var (i, pluginInfo) in snapshot.Index())
        {
            plugins[i] = pluginInfo.Value;
        }

        return plugins;
    }
}
