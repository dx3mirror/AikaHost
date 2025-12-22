using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginInstanceFactoryRegistry
{
    Task<IPlugin> CreateInstanceAsync(LoadedPluginInfo pluginInfo, IServiceProvider bootstrapServices, CancellationToken cancellationToken);

    IPluginInstanceFactoryRegistry RegisterFactory(PluginLoadType forType, IPluginInstanceFactory factory);
    IPluginInstanceFactoryRegistry RegisterFactory(PluginLoadType forType, Type factoryType);
    IPluginInstanceFactoryRegistry RegisterFactory<TFactory>(PluginLoadType forType) where TFactory : IPluginInstanceFactory;
}

