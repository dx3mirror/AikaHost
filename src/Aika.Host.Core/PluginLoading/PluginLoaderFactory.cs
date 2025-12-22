using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.PluginLoading;

internal class PluginLoaderFactory : IPluginLoaderFactory
{
    private readonly Dictionary<PluginLoadType, IPluginLoader> _factory;

    public PluginLoaderFactory(IEnumerable<IPluginLoader> pluginLoaders)
    {
        _factory = pluginLoaders.ToDictionary(key => key.LoadType);
    }

    public IPluginLoader GetLoader(InternalPluginManifest manifest)
    {
        if (_factory.TryGetValue(manifest.PluginLoadType, out var pluginLoader))
            return pluginLoader;

        throw new InvalidOperationException($"Failed to get plugin loader for load type '{manifest.PluginLoadType}'");
    }
}
