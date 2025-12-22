using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

/// <summary>
/// Discovers and loads plugin manifests from the file system.
/// Scans plugin directories and deserializes manifest files into internal representation.
/// </summary>
internal interface IManifestDiscovery
{
    /// <summary>
    /// Asynchronously scans the specified directory for plugin manifests and loads them.
    /// Searches for plugin.json files in subdirectories and deserializes them into manifest objects.
    /// </summary>
    /// <param name="pathToPluginDirrectory">Root directory path containing plugin subdirectories.</param>
    /// <param name="cancellationToken">Token to cancel the discovery operation.</param>
    /// <returns>A task containing a read-only collection of discovered and loaded plugin manifests.</returns>
    Task<IReadOnlyList<InternalPluginManifest>> LoadPluginManifestsAsync(string pathToPluginDirrectory, CancellationToken cancellationToken);
}

