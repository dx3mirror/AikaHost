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
        if (manifests.Count == 0)
            return true;
        
        var availableVersionByPluginId = GetAvailableVersions(manifests);
        foreach (var manifest in manifests)
        {
            if (IsValid(manifest, availableVersionByPluginId) is false)
            {
                return false;
            }
        }

        return true;
    }

    private Dictionary<string, NuGetVersion> GetAvailableVersions(IReadOnlyList<InternalPluginManifest> manifests)
    {
        var availableVersions = new Dictionary<string, NuGetVersion>();
        foreach (var manifest in GetFilteredManifests(manifests))
        {
            if (availableVersions.TryGetValue(manifest.Id, out var currentVersion))
            {
                var higherVersion = currentVersion > manifest.Version
                    ? currentVersion
                    : manifest.Version;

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

    private IEnumerable<InternalPluginManifest> GetFilteredManifests(IEnumerable<InternalPluginManifest> manifests)
    {
        foreach (var manifest in manifests)
        {
            if (manifest.RequiredHostVersion is not null
                && manifest.RequiredHostVersion.Satisfies(_currentHostVersion) is false)
            {
                _logger.LogWarning("Skipping plugin '{Plugin}': requires Aika host version {Version}", manifest.FullId, manifest.RequiredHostVersion.ToNormalizedString());
                continue;
            }

            yield return manifest;
        }
    }

    private bool IsValid(InternalPluginManifest manifest, Dictionary<string, NuGetVersion> availableVersionByPluginId)
    {
        if (manifest.Dependencies is null || manifest.Dependencies.Length == 0)
            return true;

        foreach (var dependency in manifest.Dependencies)
        {
            if (availableVersionByPluginId.TryGetValue(dependency.PluginId, out var availableVersion) is false)
            {
                _logger.LogWarning("The plugin '{Plugin}' requires missing dependency: {Dep}", manifest.Id, dependency.PluginId);
                return false;
            }

            if (dependency.Version.Satisfies(availableVersion) is false)
            {
                _logger.LogWarning("Plugin '{Plugin}' requires '{Dependency}' {RequiredVersion}, but only version {AvailableVersion} is available",
                    manifest.FullId, dependency.PluginId, dependency.Version.ToShortString(), availableVersion);
                return false;
            }
        }

        return true;
    }

    public IReadOnlyCollection<InternalPluginManifest> Resolve(IReadOnlyList<InternalPluginManifest> manifests)
    {
        if (manifests.Count == 0)
            return [];

        var availableVersionByPluginId = GetAvailableVersions(manifests);
        var result = new List<InternalPluginManifest>();
        foreach (var manifest in manifests)
        {
            if (IsValid(manifest, availableVersionByPluginId))
            {
                result.Add(manifest);
            }
        }

        return result;
    }
}
