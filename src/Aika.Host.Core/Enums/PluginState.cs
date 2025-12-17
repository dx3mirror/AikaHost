namespace Aika.Host.Core.Enums;

/// <summary>
/// Represents the lifecycle state of a plugin.
/// </summary>
public enum PluginState : byte
{
    /// <summary>
    /// Plugin manifest has been discovered.
    /// </summary>
    Discovered,

    /// <summary>
    /// Plugin dependencies have been validated.
    /// </summary>
    Validated,

    /// <summary>
    /// Plugin is currently being loaded.
    /// </summary>
    Loading,

    /// <summary>
    /// Assembly has been loaded (in-process) or process has been started (out-of-process).
    /// </summary>
    Loaded,

    /// <summary>
    /// Plugin initialization (InitAsync) is in progress.
    /// </summary>
    Initializing,

    /// <summary>
    /// Plugin initialization (InitAsync) has completed successfully.
    /// </summary>
    Initialized,

    /// <summary>
    /// Plugin startup (StartAsync) is in progress.
    /// </summary>
    Starting,

    /// <summary>
    /// Plugin is running (StartAsync completed successfully).
    /// </summary>
    Running,

    /// <summary>
    /// Plugin shutdown (StopAsync) is in progress.
    /// </summary>
    Stopping,

    /// <summary>
    /// Plugin has been stopped successfully.
    /// </summary>
    Stopped,

    /// <summary>
    /// Plugin failed at any lifecycle stage.
    /// </summary>
    Failed,

    /// <summary>
    /// Plugin is being unloaded (for in-process plugins with collectible AssemblyLoadContext).
    /// </summary>
    Unloading
}

