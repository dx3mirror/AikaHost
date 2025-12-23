namespace Aika.Host.Core.PluginLoading.Pipeline;

/// <summary>
/// Delegate that represents the next stage in the plugin-loading pipeline.
/// </summary>
internal delegate Task PluginLoadingDelegate(PluginLoadingContext context);


