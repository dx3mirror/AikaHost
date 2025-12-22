namespace Aika.Host.Core.Models.PluginLoading;

internal sealed class PluginRuntime
{
    public required string Executable { get; init; }
    public required string Entrypoint { get; init; }
    public string? Args { get; init; }
}