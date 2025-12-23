using Aika.Attributes;
using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Constants;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using Aika.Host.Core.PluginLoading.Reflection;
using Microsoft.Extensions.Logging;
using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Aika.Host.Core.PluginLoading;

internal class InProcessPluginLoader(ILogger<InProcessPluginLoader> logger) : IPluginLoader
{
    public PluginLoadType LoadType { get; } = PluginLoadType.InProcess;

    private readonly ILogger<InProcessPluginLoader> _logger = logger;

    private static readonly Lazy<ImmutableArray<string>> _runtimeAssemblyPaths = new(
        static () => [.. EnumerateRuntimeAssemblyPaths()],
        isThreadSafe: true);

    public Task<LoadedPluginInfo> LoadAsync(InternalPluginManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        cancellationToken.ThrowIfCancellationRequested();

        var pluginDllPath = ResolvePluginDllPath(manifest, cancellationToken);
        _logger.LogInformation("Loading plugin '{PluginId}' from '{Path}'", manifest.FullId, pluginDllPath);

        var loadContext = new PluginLoadContext(pluginDllPath);
        var assembly = loadContext.LoadFromAssemblyPath(pluginDllPath);

        var pluginType = FindPluginTypeIn(assembly);
        var result = LoadedPluginInfo.LoadAsInProcess(manifest, loadContext, assembly, pluginType);
        return Task.FromResult(result);
    }

    private string ResolvePluginDllPath(InternalPluginManifest manifest, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(manifest.PathToPluginFolder))
        {
            throw new InvalidOperationException("Manifest PathToPluginFolder is not set.");
        }

        var pluginDirectory = Path.GetFullPath(manifest.PathToPluginFolder);
        if (!Directory.Exists(pluginDirectory))
        {
            throw new InvalidOperationException($"Plugin directory '{pluginDirectory}' does not exist.");
        }

        if (!string.IsNullOrWhiteSpace(manifest.PluginDllName))
        {
            if (TryResolveByDllName(pluginDirectory, manifest.PluginDllName!, out var byNamePath))
            {
                return byNamePath;
            }

            _logger.LogWarning(
                "Failed to find DLL '{DllName}' in plugin directory '{Dir}'. Falling back to assembly scanning...",
                manifest.PluginDllName,
                pluginDirectory);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return ResolveByAssemblyScanning(pluginDirectory);
    }

    private static bool TryResolveByDllName(string pluginDirectory, string dllName, out string absolutePath)
    {
        absolutePath = string.Empty;

        var match = Directory
            .EnumerateFiles(pluginDirectory, dllName, SearchOption.AllDirectories)
            .FirstOrDefault();

        if (match is null)
        {
            return false;
        }

        absolutePath = Path.GetFullPath(match);
        return true;
    }

    private static string ResolveByAssemblyScanning(string pluginDirectory)
    {
        var pluginAssemblies = Directory.EnumerateFiles(
            pluginDirectory,
            RuntimeConstants.FileExtensionPatterns.Dll,
            SearchOption.AllDirectories
        ).ToArray();

        if (pluginAssemblies.Length == 0)
        {
            throw new InvalidOperationException($"No DLLs found in plugin directory '{pluginDirectory}'.");
        }

        var aikaSdkAssembly = typeof(IPlugin).Assembly.Location;

        // MetadataLoadContext requires a set of assembly paths for type/attribute resolution.
        // We cache runtime assembly paths because enumerating runtime directory is expensive.
        var baseResolverPaths = new List<string>(_runtimeAssemblyPaths.Value.Length + 2);
        baseResolverPaths.AddRange(_runtimeAssemblyPaths.Value);
        baseResolverPaths.Add(aikaSdkAssembly);

        // NOTE: we add one plugin assembly path dynamically per iteration (last element).
        baseResolverPaths.Add(pluginAssemblies[0]);
        var resolverPaths = baseResolverPaths.ToArray();

        foreach (var dllPath in pluginAssemblies)
        {
            try
            {
                var absolutePath = Path.GetFullPath(dllPath);
                resolverPaths[^1] = absolutePath;

                var resolver = new PathAssemblyResolver(resolverPaths);
                using var metadata = new MetadataLoadContext(resolver);
                var assembly = metadata.LoadFromAssemblyPath(absolutePath);

                var isPluginAssembly = assembly
                    .GetCustomAttributesData()
                    .Any(a => a.AttributeType.Name == nameof(PluginAssemblyAttribute));

                if (isPluginAssembly)
                {
                    return absolutePath;
                }
            }
            catch (Exception)
            {
                continue;
            }
        }

        throw new InvalidOperationException(
            $"Failed to find plugin DLL in directory '{pluginDirectory}'. Specify the DLL name in the manifest or use the assembly '{nameof(PluginAssemblyAttribute)}' attribute.");
    }

    private static Type FindPluginTypeIn(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var ipluginType = typeof(IPlugin);

        Type[] types;
        try
        {
            types = assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = ex.Types.Where(t => t is not null).Cast<Type>().ToArray();
        }

        foreach (var type in types)
        {
            var isAssignable = ipluginType.IsAssignableFrom(type);

            if (isAssignable && !type.IsInterface && !type.IsAbstract)
            {
                return type;
            }
        }

        throw new InvalidOperationException("Assembly must contain type implementing IPlugin");
    }

    private static IEnumerable<string> EnumerateRuntimeAssemblyPaths()
    {
        var runtimeDir = RuntimeEnvironment.GetRuntimeDirectory();
        if (string.IsNullOrWhiteSpace(runtimeDir) || !Directory.Exists(runtimeDir))
        {
            return [];
        }

        return Directory.EnumerateFiles(runtimeDir, RuntimeConstants.FileExtensionPatterns.Dll, SearchOption.TopDirectoryOnly);
    }
}
