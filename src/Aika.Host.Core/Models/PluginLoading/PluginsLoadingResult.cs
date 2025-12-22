namespace Aika.Host.Core.Models.PluginLoading;

internal sealed class PluginsLoadingResult
{
    public required IReadOnlyList<LoadedPluginInfo> SuccessfullLoaded { get; set; }
    public required IReadOnlyList<PluginLoadError> Errors { get; set; }

    public bool IsSuccess => Errors.Count == 0;
    public bool IsFailure => IsSuccess is false;
}
