using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.DependencyInjection;

namespace Aika.Host.Core.PluginLoading;

internal class PluginInstanceFactoryRegistry(IServiceProvider serviceProvider) : IPluginInstanceFactoryRegistry
{
    private readonly Dictionary<PluginLoadType, IPluginInstanceFactory> _factories = [];
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public async Task<IPlugin> CreateInstanceAsync(LoadedPluginInfo pluginInfo, IServiceProvider bootstrapServices, CancellationToken cancellationToken)
    {
        if (_factories.TryGetValue(pluginInfo.Manifest.PluginLoadType, out var factory))
        {
            var plugin = await factory.CreateInstanceAsync(pluginInfo, bootstrapServices, cancellationToken);
            return plugin;
        }

        throw new InvalidOperationException($"Factory for type {pluginInfo.Manifest.PluginLoadType} not registered");
    }

    public IPluginInstanceFactoryRegistry RegisterFactory(PluginLoadType forType, IPluginInstanceFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        if (_factories.ContainsKey(forType))
            throw new InvalidOperationException($"Plugin factory for type {forType} already registered.");

        _factories.Add(forType, factory);
        return this;
    }

    public IPluginInstanceFactoryRegistry RegisterFactory(PluginLoadType forType, Type factoryType)
    {
        var factory = _serviceProvider.GetRequiredService(factoryType)
            as IPluginInstanceFactory
            ?? throw new InvalidOperationException($"Type {factoryType.Name} must implement {nameof(IPluginInstanceFactory)}");
        
        return RegisterFactory(forType, factory);
    }

    public IPluginInstanceFactoryRegistry RegisterFactory<TFactory>(PluginLoadType forType) where TFactory : IPluginInstanceFactory
    {
        return RegisterFactory(forType, typeof(TFactory));
    }
}
