namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginRegistry
{
    IReadOnlyList<IPlugin> GetAll();
    IPlugin Get(string pluginId);
}
