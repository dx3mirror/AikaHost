using System.Reflection;
using System.Runtime.Loader;

namespace Aika.Host.Core.PluginLoading.Reflection;

public class PluginLoadContext(string pluginPath) : 
    AssemblyLoadContext(name: Path.GetFileNameWithoutExtension(pluginPath))
{
    private readonly AssemblyDependencyResolver _resolver = new(pluginPath);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (IsFriendlyAssembly(assemblyName))
        {
            return null;
        }

        var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);
        if (assemblyPath != null)
        {
            return LoadFromAssemblyPath(assemblyPath);
        }

        return null;
    }

    private static bool IsFriendlyAssembly(AssemblyName assemblyName)
        => assemblyName.Name == "Aika";
    

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return libraryPath != null
            ? LoadUnmanagedDllFromPath(libraryPath)
            : IntPtr.Zero;
    }
}