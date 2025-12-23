using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Models;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;
using NuGet.Versioning;

namespace Aika.Host.Core.PluginLoading;

internal class PluginDependencyResolver(AikaHostOptions hostOptions, ILogger<PluginDependencyResolver> logger) : IPluginDependencyResolver
{
    private readonly ILogger<PluginDependencyResolver> _logger = logger;
    private readonly NuGetVersion _currentHostVersion = hostOptions.CurrentHostVersion;

    public bool Validate(IReadOnlyList<InternalPluginManifest> manifests)
    {
        ArgumentNullException.ThrowIfNull(manifests);

        if (manifests.Count == 0)
        {
            return true;
        }
        
        var availableVersionByPluginId = BuildAvailableVersionsByPluginId(manifests);

        foreach (var manifest in manifests)
        {
            if (!AreDependenciesSatisfied(manifest, availableVersionByPluginId))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Builds a dictionary of "available plugin versions" by plugin id, after filtering out plugins incompatible with current host.
    /// For duplicates, the highest version wins.
    /// </summary>
    private Dictionary<string, NuGetVersion> BuildAvailableVersionsByPluginId(IReadOnlyList<InternalPluginManifest> manifests)
    {
        var availableVersions = new Dictionary<string, NuGetVersion>(StringComparer.Ordinal);
        foreach (var manifest in EnumerateHostCompatibleManifests(manifests))
        {
            if (availableVersions.TryGetValue(manifest.Id, out var currentVersion))
            {
                var higherVersion = currentVersion >= manifest.Version ? currentVersion : manifest.Version;

                _logger.LogWarning("Found duplicate plugin '{Plugin}'. Using version {Version}", manifest.Id, higherVersion);
                availableVersions[manifest.Id] = higherVersion;
            }
            else
            {
                availableVersions[manifest.Id] = manifest.Version;
            }
        }

        return availableVersions;
    }

    /// <summary>
    /// Filters out plugins that are incompatible with current host version.
    /// </summary>
    private IEnumerable<InternalPluginManifest> EnumerateHostCompatibleManifests(IEnumerable<InternalPluginManifest> manifests)
    {
        foreach (var manifest in manifests)
        {
            if (manifest.RequiredHostVersion?.Satisfies(_currentHostVersion) == false)
            {
                _logger.LogWarning("Skipping plugin '{Plugin}': requires Aika host version {Version}", manifest.FullId, manifest.RequiredHostVersion.ToNormalizedString());
                continue;
            }

            yield return manifest;
        }
    }

    private bool AreDependenciesSatisfied(InternalPluginManifest manifest, IReadOnlyDictionary<string, NuGetVersion> availableVersionByPluginId)
    {
        if (manifest.Dependencies is null || manifest.Dependencies.Length == 0)
        {
            return true;
        }

        foreach (var dependency in manifest.Dependencies)
        {
            if (!availableVersionByPluginId.TryGetValue(dependency.PluginId, out var availableVersion))
            {
                _logger.LogCritical("The plugin '{Plugin}' requires missing dependency: {Dep}", manifest.Id, dependency.PluginId);
                return false;
            }

            if (!dependency.Version.Satisfies(availableVersion))
            {
                _logger.LogCritical("Plugin '{Plugin}' requires '{Dependency}' {RequiredVersion}, but version {AvailableVersion} is available",
                    manifest.FullId, dependency.PluginId, dependency.Version.ToShortString(), availableVersion);
                return false;
            }
        }

        return true;
    }

    public IReadOnlyCollection<InternalPluginManifest> Resolve(IReadOnlyList<InternalPluginManifest> manifests)
    {
        ArgumentNullException.ThrowIfNull(manifests);

        if (manifests.Count == 0)
            return [];

        var availableVersionByPluginId = BuildAvailableVersionsByPluginId(manifests);
        var result = new List<InternalPluginManifest>();
        foreach (var manifest in manifests)
        {
            if (AreDependenciesSatisfied(manifest, availableVersionByPluginId))
            {
                result.Add(manifest);
            }
        }

        return result;
    }
}
