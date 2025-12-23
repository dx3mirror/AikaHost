using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using System.Diagnostics;

namespace Aika.Host.Core.PluginLoading.Reflection;

public class SharedContractsLoadContext : AssemblyLoadContext
{
    private static SharedContractsLoadContext? _instance;
    private readonly ConcurrentDictionary<string, Assembly> _loadedContracts = new();
    private string? _pluginsRootPath;

    public static SharedContractsLoadContext Instance => _instance ??= new SharedContractsLoadContext();

    private SharedContractsLoadContext() : base("SharedContracts", isCollectible: false) 
    {
        Resolving += OnResolving;
    }

    private Assembly? OnResolving(AssemblyLoadContext context, AssemblyName assemblyName)
    {
        var name = assemblyName.Name ?? string.Empty;
        Debug.WriteLine($"[SharedContractsLoadContext.OnResolving] Request: {name}");
        
        if (name == "Aika"
            || name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
        {
            Debug.WriteLine($"[SharedContractsLoadContext.OnResolving] '{name}' is friendly assembly -> delegating to Default context");
            return null;
        }
        
        if (_pluginsRootPath != null && Directory.Exists(_pluginsRootPath))
        {
            var files = Directory.GetFiles(_pluginsRootPath, $"{name}.dll", SearchOption.AllDirectories);
            if (files.Length > 0)
            {
                var absolutePath = Path.GetFullPath(files[0]);
                var assembly = LoadFromAssemblyPath(absolutePath);
                var loadedContext = GetLoadContext(assembly);
                Debug.WriteLine($"[SharedContractsLoadContext.OnResolving]  Loaded '{name}' from {absolutePath}");
                Debug.WriteLine($"[SharedContractsLoadContext.OnResolving]    Context: {loadedContext?.Name ?? "null"}, Location: {assembly.Location}");
                return assembly;
            }
        }

        Debug.WriteLine($"[SharedContractsLoadContext.OnResolving] '{name}' not found -> delegating to Default context");
        return null;
    }

    public void SetPluginsRootPath(string path)
    {
        var absolutePath = Path.GetFullPath(path);
        _pluginsRootPath = absolutePath;
        Debug.WriteLine($"[SharedContractsLoadContext] Root path set to: {absolutePath}");
    }

    public Assembly LoadContractIfNeeded(string assemblyName, string searchPath)
    {
        return _loadedContracts.GetOrAdd(assemblyName, name =>
        {
            Debug.WriteLine($"[SharedContractsLoadContext.LoadContract] Loading '{name}' from {searchPath}...");

            var contractFiles = Directory.GetFiles(searchPath, $"{name}.dll", SearchOption.AllDirectories);
            if (contractFiles.Length > 0)
            {
                var absolutePath = Path.GetFullPath(contractFiles[0]);
                Debug.WriteLine($"[SharedContractsLoadContext.LoadContract] Found in local dir: {absolutePath}");
                var assembly = LoadFromAssemblyPath(absolutePath);
                var loadedContext = GetLoadContext(assembly);
                Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]  Loaded '{name}'");
                Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]    Context: {loadedContext?.Name ?? "null"}");
                Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]    Location: {assembly.Location}");
                Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]    FullName: {assembly.FullName}");
                return assembly;
            }

            if (_pluginsRootPath != null && Directory.Exists(_pluginsRootPath))
            {
                contractFiles = Directory.GetFiles(_pluginsRootPath, $"{name}.dll", SearchOption.AllDirectories);
                if (contractFiles.Length > 0)
                {
                    var absolutePath = Path.GetFullPath(contractFiles[0]);
                    Debug.WriteLine($"[SharedContractsLoadContext.LoadContract] Found in root: {absolutePath}");
                    var assembly = LoadFromAssemblyPath(absolutePath);
                    var loadedContext = GetLoadContext(assembly);
                    Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]  Loaded '{name}' (via root search)");
                    Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]    Context: {loadedContext?.Name ?? "null"}");
                    Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]    Location: {assembly.Location}");
                    Debug.WriteLine($"[SharedContractsLoadContext.LoadContract]    FullName: {assembly.FullName}");
                    return assembly;
                }
            }

            Debug.WriteLine($"[SharedContractsLoadContext.LoadContract] ❌ '{name}' not found!");
            throw new FileNotFoundException($"Contract assembly {name} not found in {searchPath}" + 
                (_pluginsRootPath != null ? $" or in plugins root {_pluginsRootPath}" : ""));
        });
    }
}


public class PluginLoadContext :
    AssemblyLoadContext
{
    private readonly AssemblyDependencyResolver _resolver;
    private readonly string _pluginDirectory;

    public PluginLoadContext(string pluginPath) : 
        base(name: Path.GetFileNameWithoutExtension(pluginPath), isCollectible: true)
    {
        _resolver = new(pluginPath);
        _pluginDirectory = Path.GetDirectoryName(pluginPath)!;

        Resolving += OnResolving;
    }

    private Assembly? OnResolving(AssemblyLoadContext context, AssemblyName assemblyName)
    {
        var name = assemblyName.Name ?? string.Empty;
        Debug.WriteLine($"[{Name}.OnResolving] Request: {name}");

        if (name.Contains(".Contracts"))
        {
            Debug.WriteLine($"[{Name}.OnResolving] '{name}' is Contracts -> delegating to Load()");
            return null;
        }

        if (IsFriendlyAssembly(assemblyName))
        {
            Debug.WriteLine($"[{Name}.OnResolving] '{name}' is friendly assembly -> delegating to Default context");
            return null;
        }

        var localPath = Path.Combine(_pluginDirectory, $"{name}.dll");
        if (File.Exists(localPath))
        {
            var absolutePath = Path.GetFullPath(localPath);
            var assembly = LoadFromAssemblyPath(absolutePath);
            var loadedContext = GetLoadContext(assembly);
            Debug.WriteLine($"[{Name}.OnResolving]  Loaded '{name}' from local: {absolutePath}");
            Debug.WriteLine($"[{Name}.OnResolving]    Context: {loadedContext?.Name ?? "null"}");
            return assembly;
        }

        Debug.WriteLine($"[{Name}.OnResolving] '{name}' not found locally");
        return null;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var name = assemblyName.Name ?? string.Empty;
        Debug.WriteLine($"[{Name}.Load] Request: {name}, Version: {assemblyName.Version}");

        if (name == "Aika" 
            || name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase))
        {
            Debug.WriteLine($"[{Name}.Load] '{name}' is friendly -> delegating to Default context");
            return null;
        }

        if (name.Contains(".Contracts"))
        {
            try
            {
                Debug.WriteLine($"[{Name}.Load] '{name}' is Contracts -> loading via SharedContractsLoadContext");
                var contractAssembly = SharedContractsLoadContext.Instance.LoadContractIfNeeded(name, _pluginDirectory);
                var loadedContext = GetLoadContext(contractAssembly);
                Debug.WriteLine($"[{Name}.Load]  Got contract '{name}' from SharedContractsLoadContext");
                Debug.WriteLine($"[{Name}.Load]    Context: {loadedContext?.Name ?? "null"}");
                Debug.WriteLine($"[{Name}.Load]    Location: {contractAssembly.Location}");
                return contractAssembly;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[{Name}.Load] ❌ Failed to load contract '{name}': {ex.Message}");
                throw;
            }
        }

        var sharedAssembly = SharedContractsLoadContext.Instance.Assemblies
            .FirstOrDefault(a => a.GetName().Name == name);
        
        if (sharedAssembly != null)
        {
            var sharedContext = GetLoadContext(sharedAssembly);
            Debug.WriteLine($"[{Name}.Load] '{name}' already loaded in SharedContractsLoadContext -> reusing");
            Debug.WriteLine($"[{Name}.Load]    Context: {sharedContext?.Name ?? "null"}");
            Debug.WriteLine($"[{Name}.Load]    Location: {sharedAssembly.Location}");
            return sharedAssembly;
        }

        var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
        if (assemblyPath != null)
        {
            Debug.WriteLine($"[{Name}.Load] Resolved via AssemblyDependencyResolver: {assemblyPath}");
            var assembly = LoadFromAssemblyPath(assemblyPath);
            var loadedContext = GetLoadContext(assembly);
            Debug.WriteLine($"[{Name}.Load]  Loaded '{name}'");
            Debug.WriteLine($"[{Name}.Load]    Context: {loadedContext?.Name ?? "null"}");
            return assembly;
        }

        var localPath = Path.Combine(_pluginDirectory, $"{name}.dll");
        if (File.Exists(localPath))
        {
            var absolutePath = Path.GetFullPath(localPath);
            Debug.WriteLine($"[{Name}.Load] Found locally: {absolutePath}");
            var assembly = LoadFromAssemblyPath(absolutePath);
            var loadedContext = GetLoadContext(assembly);
            Debug.WriteLine($"[{Name}.Load] Loaded '{name}'");
            Debug.WriteLine($"[{Name}.Load]    Context: {loadedContext?.Name ?? "null"}");
            return assembly;
        }

        Debug.WriteLine($"[{Name}.Load] '{name}' not found -> returning null");
        return null;
    }

    private static bool IsFriendlyAssembly(AssemblyName assemblyName)
    {
        var name = assemblyName.Name ?? string.Empty;
        return name == "Aika"
            || name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("Microsoft.", StringComparison.OrdinalIgnoreCase);
    }
}
