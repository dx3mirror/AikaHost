namespace Aika.Host.Core.Models;

internal sealed class PluginLoadError
{
    public required InternalPluginManifest Manifest { get; init; }
    public required Exception Exception { get; init; }
    public string ErrorMessage => Exception.Message;
}
