using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace Aika.Host.Core.PluginLoading.Reflection;

/// <summary>
/// Isolated <see cref="AssemblyLoadContext"/> for a single plugin and its private dependencies.
/// Contract assemblies are delegated to <see cref="SharedContractsLoadContext"/> to keep type identity consistent.
/// </summary>
public sealed class PluginLoadContext : AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private readonly string _pluginDirectory;

    public PluginLoadContext(string pluginPath)
        : base(name: GetContextName(pluginPath), isCollectible: true)
    {
        ArgumentException.ThrowIfNullOrEmpty(pluginPath);

        var fullPluginPath = Path.GetFullPath(pluginPath);

        _resolver = new(fullPluginPath);
        _pluginDirectory = Path.GetDirectoryName(fullPluginPath)
            ?? throw new ArgumentException($"Plugin path '{pluginPath}' does not contain a directory.", nameof(pluginPath));

        Resolving += OnResolving;
    }

    private Assembly? OnResolving(AssemblyLoadContext context, AssemblyName assemblyName)
    {
        var name = assemblyName.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        // Contracts are handled by Load() to ensure they go through SharedContractsLoadContext.
        if (AssemblyNameClassifier.IsContractsAssembly(name))
        {
            return null;
        }

        if (AssemblyNameClassifier.IsFrameworkOrHostAssembly(name))
        {
            return null;
        }

        var localPath = Path.Combine(_pluginDirectory, $"{name}.dll");
        if (!File.Exists(localPath))
        {
            return null;
        }

        return LoadFromAssemblyPath(Path.GetFullPath(localPath));
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var name = assemblyName.Name;
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        if (AssemblyNameClassifier.IsFrameworkOrHostAssembly(name))
        {
            return null;
        }

        if (AssemblyNameClassifier.IsContractsAssembly(name))
        {
            return SharedContractsLoadContext.Instance.LoadContractIfNeeded(name, _pluginDirectory);
        }

        var sharedAssembly = SharedContractsLoadContext.Instance.Assemblies
            .FirstOrDefault(a => string.Equals(a.GetName().Name, name, StringComparison.OrdinalIgnoreCase));
        
        if (sharedAssembly != null)
        {
            return sharedAssembly;
        }

        var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
        if (assemblyPath != null)
        {
            return LoadFromAssemblyPath(assemblyPath);
        }

        var localPath = Path.Combine(_pluginDirectory, $"{name}.dll");
        if (File.Exists(localPath))
        {
            return LoadFromAssemblyPath(Path.GetFullPath(localPath));
        }

        return null;
    }

    protected override nint LoadUnmanagedDll(string unmanagedDllName)
    {
        if (string.IsNullOrWhiteSpace(unmanagedDllName))
        {
            return nint.Zero;
        }

        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        if (path is null)
        {
            return nint.Zero;
        }

        return LoadUnmanagedDllFromPath(path);
    }

    private static string GetContextName(string pluginPath)
    {
        if (string.IsNullOrWhiteSpace(pluginPath))
        {
            return "Plugin";
        }

        try
        {
            return Path.GetFileNameWithoutExtension(pluginPath);
        }
        catch
        {
            return "Plugin";
        }
    }
}

internal static class AssemblyNameClassifier
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsContractsAssembly(string simpleName)
        => simpleName.Contains(".Contracts", StringComparison.OrdinalIgnoreCase);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsFrameworkOrHostAssembly(string simpleName)
        => simpleName.Equals("Aika", StringComparison.OrdinalIgnoreCase)
           || simpleName.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
           || simpleName.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase);
}
