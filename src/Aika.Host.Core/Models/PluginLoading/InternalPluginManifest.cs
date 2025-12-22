using Aika.Host.Core.Enums;

namespace Aika.Host.Core.Models.PluginLoading;

internal sealed class InternalPluginManifest : PluginManifest
{
    public PluginRuntime? Runtime { get; init; }
    
    public string? PluginDllName { get; set; }
    public string PathToPluginFolder { get; set; } = null!;
    public PluginLoadType PluginLoadType { get; set; }
}