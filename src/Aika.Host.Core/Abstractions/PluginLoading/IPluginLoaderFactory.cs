using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

internal interface IPluginLoaderFactory
{
    IPluginLoader GetLoader(InternalPluginManifest manifest);
}
