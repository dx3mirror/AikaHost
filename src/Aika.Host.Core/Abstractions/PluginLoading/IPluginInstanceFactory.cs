using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginInstanceFactory
{
    Task<IPlugin> CreateInstanceAsync(LoadedPluginInfo pluginInfo, IServiceProvider bootstrapServices, CancellationToken cancellationToken);
}