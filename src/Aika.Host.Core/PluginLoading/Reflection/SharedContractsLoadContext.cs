using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Threading;

namespace Aika.Host.Core.PluginLoading.Reflection;

/// <summary>
/// Shared <see cref="AssemblyLoadContext"/> used to load and cache contract assemblies.
/// Contracts are intentionally loaded once and reused across plugins to ensure type identity.
/// </summary>
public sealed class SharedContractsLoadContext : AssemblyLoadContext
{
    private static readonly Lazy<SharedContractsLoadContext> _instance = new(
        static () => new SharedContractsLoadContext(),
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Cache for contract assemblies (key: simple name). Case-insensitive by design.
    /// First resolved contract wins and becomes shared for all plugins.
    /// </summary>
    private readonly ConcurrentDictionary<string, Lazy<Assembly>> _contracts = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Optional fallback root directory used to search for contracts (e.g. plugins root folder).
    /// </summary>
    private volatile string? _pluginsRootPath;

    public static SharedContractsLoadContext Instance => _instance.Value;

    private SharedContractsLoadContext() : base("SharedContracts", isCollectible: false)
    {
        Resolving += OnResolving;
    }

    /// <summary>
    /// Sets a root directory used as a fallback search location for contracts.
    /// </summary>
    public void SetPluginsRootPath(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        _pluginsRootPath = Path.GetFullPath(path);
    }

    public Assembly LoadContractIfNeeded(string assemblySimpleName, string primarySearchDirectory)
    {
        ArgumentException.ThrowIfNullOrEmpty(assemblySimpleName);
        ArgumentException.ThrowIfNullOrEmpty(primarySearchDirectory);

        var lazy = _contracts.GetOrAdd(
            assemblySimpleName,
            name => new Lazy<Assembly>(
                () => LoadContractCore(name, primarySearchDirectory),
                LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return lazy.Value;
        }
        catch
        {
            // If first resolution failed, allow retries (e.g. directory structure changed).
            _contracts.TryRemove(assemblySimpleName, out _);
            throw;
        }
    }

    private Assembly? OnResolving(AssemblyLoadContext context, AssemblyName assemblyName)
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

        if (!TryFindAssemblyPath(_pluginsRootPath, name, out var absolutePath))
        {
            return null;
        }

        return LoadFromAssemblyPath(absolutePath);
    }

    private Assembly LoadContractCore(string assemblySimpleName, string primarySearchDirectory)
    {
        if (TryFindAssemblyPath(primarySearchDirectory, assemblySimpleName, out var absolutePath)
            || TryFindAssemblyPath(_pluginsRootPath, assemblySimpleName, out absolutePath))
        {
            return LoadFromAssemblyPath(absolutePath);
        }

        throw new FileNotFoundException(
            $"Contract assembly '{assemblySimpleName}' not found in '{primarySearchDirectory}'"
            + (_pluginsRootPath is not null ? $" or plugins root '{_pluginsRootPath}'." : "."));
    }

    private static bool TryFindAssemblyPath(string? root, string assemblySimpleName, out string absolutePath)
    {
        absolutePath = string.Empty;

        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            return false;

        try
        {
            var found = Directory
                .EnumerateFiles(root, $"{assemblySimpleName}.dll", SearchOption.AllDirectories)
                .FirstOrDefault();

            if (found is null)
            {
                return false;
            }

            absolutePath = Path.GetFullPath(found);
            {
                return true;
            }
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
