using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using System.Text.Json;

namespace Aika.Host.Core.PluginLoading;

internal class ManifestDiscovery : IManifestDiscovery
{
    public async Task<IReadOnlyList<InternalPluginManifest>> LoadPluginManifestsAsync(string pathToPluginDirrectory, CancellationToken cancellationToken)
    {
        if (Directory.Exists(pathToPluginDirrectory) is false)
            throw new InvalidOperationException($"Failed to find plugin directory by path '{pathToPluginDirrectory}'");

        var manifestFiles = Directory.GetFiles(
            pathToPluginDirrectory, 
            PluginBase.PluginManifestFileName, 
            SearchOption.AllDirectories
        );

        if (manifestFiles.Length == 0)
            return [];

        var loadTasks = manifestFiles.Select(file => LoadFromAsync(file, cancellationToken));
        return await Task.WhenAll(loadTasks);
    }

    private static async Task<InternalPluginManifest> LoadFromAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var json = await File.ReadAllTextAsync(path, cancellationToken);
        var manifest = JsonSerializer.Deserialize<InternalPluginManifest>(json)
            ?? throw new InvalidOperationException($"Failed to parse plugin manifest from file '{path}'");

        manifest.PathToPluginFolder = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("Failed to get path to plugin directory");

        manifest.PluginLoadType = manifest.Runtime switch
        {
            null => PluginLoadType.InProcess,
            _ => PluginLoadType.OutOfProcess
        };
        
        return manifest;
    }
}
