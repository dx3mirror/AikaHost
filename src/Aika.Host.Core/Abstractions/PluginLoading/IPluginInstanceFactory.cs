using Aika.Host.Core.Models;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginInstanceFactory
{
    Task<IPlugin> CreateInstanceAsync(LoadedPluginInfo pluginInfo, IServiceProvider bootstrapServices, CancellationToken cancellationToken);
}