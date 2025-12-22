using Aika.Host.Core.Models.PluginLoading;

namespace Aika.Host.Core.Abstractions.PluginLoading;

/// <summary>
/// Resolves and validates plugin dependencies to determine a valid load order.
/// Ensures all required dependencies are present and detects circular dependency issues.
/// </summary>
internal interface IPluginDependencyResolver
{
    /// <summary>
    /// Analyzes plugin manifests to resolve dependencies and establish.
    /// Validates that all declared dependencies are satisfied.
    /// </summary>
    /// <param name="manifests">Collection of plugin manifests to analyze for dependency resolution.</param>
    /// <returns>
    /// <c>true</c> if all dependencies are resolved successfully; 
    /// otherwise, <c>false</c> if dependencies are missing.
    /// </returns>
    bool Validate(IReadOnlyList<InternalPluginManifest> manifests);

    /// <summary>
    /// Analyzes plugin manifests to resolve dependencies and establish.
    /// Returning all valid plugin manifests.
    /// </summary>
    /// <param name="manifests">Collection of plugin manifests to analyze for dependency resolution.</param>
    /// <returns>
    /// Collection of valid plugins
    /// </returns>
    public IReadOnlyCollection<InternalPluginManifest> Resolve(IReadOnlyList<InternalPluginManifest> manifests);
}

