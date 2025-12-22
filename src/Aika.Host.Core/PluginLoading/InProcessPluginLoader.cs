using Aika.Attributes;
using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Constants;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using Aika.Host.Core.PluginLoading.Reflection;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Aika.Host.Core.PluginLoading;

internal class InProcessPluginLoader(ILogger<InProcessPluginLoader> logger) : IPluginLoader
{
    public PluginLoadType LoadType { get; } = PluginLoadType.InProcess;

    private readonly ILogger<InProcessPluginLoader> _logger = logger;

    public Task<LoadedPluginInfo> LoadAsync(InternalPluginManifest manifest, CancellationToken cancellationToken)
    {
        var path = GetPahtToDll(manifest);
        _logger.LogInformation("Loading plugin '{path}'", path);
        
        var loadContext = new PluginLoadContext(path);
        var assembly = loadContext.LoadFromAssemblyPath(path);

        var pluginType = FindPluginTypeIn(assembly);
        var result = LoadedPluginInfo.LoadAsInProcess(manifest, loadContext, assembly, pluginType);
        return Task.FromResult(result);
    }

    private string GetPahtToDll(InternalPluginManifest manifest)
    {
        if (manifest.PluginDllName is not null 
            && TryGetPathByDllName(manifest, out var path))
        {
            return path;
        }

        return GetPathByAssemlyScaning(manifest);
    }

    private bool TryGetPathByDllName(InternalPluginManifest manifest, out string path)
    {
        var dllName = Directory
            .GetFiles(manifest.PathToPluginFolder, manifest.PluginDllName!, SearchOption.AllDirectories)
            .FirstOrDefault();

        if (dllName is null)
        {
            path = string.Empty;
            _logger.LogWarning("Failed to find DLL '{name}' in plugin directory '{dir}'. Ensure 'plugin.json' manifest contains valid DLL name. Using assembly scanning...", manifest.PluginDllName, manifest.PathToPluginFolder);
            return false;
        }

        path = Path.GetFullPath(dllName);
        return true;
    }

    private static string GetPathByAssemlyScaning(InternalPluginManifest manifest)
    {
        var pluginAssemblies = Directory.GetFiles(
            manifest.PathToPluginFolder,
            RuntimeConstants.FileExtensionPatterns.Dll,
            SearchOption.AllDirectories
        );
        var runtimeAssemblies = Directory.GetFiles(
            RuntimeEnvironment.GetRuntimeDirectory(),
            RuntimeConstants.FileExtensionPatterns.Dll,
            SearchOption.AllDirectories
        );
        var aikaSdkAssembly = typeof(IPlugin).Assembly.Location;

        string[] usingDlls = [..runtimeAssemblies, aikaSdkAssembly, pluginAssemblies[^1]];
        foreach (var dllPath in pluginAssemblies)
        {
            try
            {
                var absolutePath = Path.GetFullPath(dllPath);
                usingDlls[^1] = absolutePath;

                var resolver = new PathAssemblyResolver(usingDlls);
                using var metadata = new MetadataLoadContext(resolver);
                var assembly = metadata.LoadFromAssemblyPath(absolutePath);

                var isPluginAssembly = assembly
                    .GetCustomAttributesData()
                    .Any(a => a.AttributeType.Name == nameof(PluginAssemblyAttribute));

                if (isPluginAssembly)
                    return absolutePath;
            }
            catch(Exception)
            {
                continue;
            }
        }

        throw new InvalidOperationException($"Failed to find plugin DLL in directory '{manifest.PathToPluginFolder}'. Specify the DLL name in the manifest or use the assembly '{nameof(PluginAssemblyAttribute)}' attribute.");
    }

    private static Type FindPluginTypeIn(Assembly assembly)
    {
        var pluginType = assembly
            .GetTypes()
            .SingleOrDefault(t => typeof(IPlugin).IsAssignableFrom(t)
                && !t.IsInterface
                && !t.IsAbstract
            ) ?? throw new InvalidOperationException("Assembly must contain type implementing IPlugin");

        return pluginType;
    }
}
