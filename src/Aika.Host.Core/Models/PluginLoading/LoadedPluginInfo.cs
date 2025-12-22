using Aika.Host.Core.Enums;
using Aika.Host.Core.PluginLoading.Reflection;
using System.Diagnostics;
using System.Reflection;

namespace Aika.Host.Core.Models.PluginLoading;

internal sealed class LoadedPluginInfo
{
    public InternalPluginManifest Manifest { get; private set; }
    public PluginState PluginState
    {
        get;
        set
        {
            if (value != PluginState.Failed && field > value)
                throw new InvalidOperationException($"Invalid state transition from {field} to {value}");

            field = value;
        }
    }

    public PluginLoadContext LoadContext
    {
        get
        {
            if (IsInProcess)
                return _loadContext!;

            throw new InvalidOperationException("Cant get load context for not in-process plugin");
        }
    }

    public Assembly PluginAssembly
    {
        get
        {
            if (IsInProcess)
                return _assembly!;
            
            throw new InvalidOperationException("Cant get assembly for not in-process plugin");
        }
    }

    public Type PluginClrType
    {
        get
        {
            if (IsInProcess)
                return _pluginClrType!;

            throw new InvalidOperationException("Cant get plugin clr type for not in-process plugin");
        }
    }

    public IPlugin PluginInstance
    {
        get => _pluginInstance ?? throw new InvalidOperationException("Cannot retrieve plugin instance: not yet created");
        set
        {
            if (_pluginInstance is not null)
                throw new InvalidOperationException("Plugin instance already set");

            _pluginInstance = value ?? throw new ArgumentNullException(nameof(value));
        }
    }

    public Process Process => _process ?? throw new InvalidOperationException("Cant get process for not out-of-process plugin.");
    public int ProcessId
    {
        get 
        {
            if (IsOutOfProcess)
                return _process!.Id;

            throw new InvalidOperationException("Cant get process id for not out-of-process plugin.");
        }
    }

    public DateTime? LastHeartbeat
    {
        get;
        set
        {
            if (field.HasValue && field > value)
                throw new InvalidOperationException("Heartbeat timestamp cannot move backwards");

            field = value;
        }
    }

    public bool IsInProcess { get; private set; }
    public bool IsOutOfProcess => IsInProcess is false;

    private readonly PluginLoadContext? _loadContext;
    private readonly Assembly? _assembly;
    private readonly Type? _pluginClrType;
    
    private readonly Process? _process;

    private IPlugin? _pluginInstance;
    
    private LoadedPluginInfo(
        InternalPluginManifest manifest, 
        PluginState pluginState,
        PluginLoadContext? loadContext, 
        Assembly? assembly, 
        Type? pluginClrType, 
        Process? process)
    {
        Manifest = manifest;
        PluginState = pluginState;
        IsInProcess = manifest.PluginLoadType is PluginLoadType.InProcess;
        _loadContext = loadContext;
        _assembly = assembly;
        _pluginClrType = pluginClrType;
        _process = process;
    }

    public static LoadedPluginInfo LoadAsOutOfProcess(InternalPluginManifest manifest, Process process)
    {
        ArgumentNullException.ThrowIfNull(manifest, nameof(manifest));
        ArgumentNullException.ThrowIfNull(process, nameof(process));
        if (manifest.PluginLoadType != PluginLoadType.OutOfProcess)
            throw new InvalidOperationException("Cant load plugin as out-of-process");

        return new LoadedPluginInfo(
            manifest,
            PluginState.Loading,
            null,
            null,
            null,
            process
        );
    }

    public static LoadedPluginInfo LoadAsInProcess(
        InternalPluginManifest manifest, 
        PluginLoadContext loadContext, 
        Assembly pluginAssembly, 
        Type pluginClrType)
    {
        ArgumentNullException.ThrowIfNull(manifest, nameof(manifest));
        ArgumentNullException.ThrowIfNull(loadContext, nameof(loadContext));
        ArgumentNullException.ThrowIfNull(pluginAssembly, nameof(pluginAssembly));
        ArgumentNullException.ThrowIfNull(pluginClrType, nameof(pluginClrType));
        if (manifest.PluginLoadType != PluginLoadType.InProcess)
            throw new InvalidOperationException("Cant load plugin as in-process");

        return new LoadedPluginInfo(
            manifest,
            PluginState.Loading,
            loadContext,
            pluginAssembly,
            pluginClrType,
            null
        );
    }

    public override string ToString()
        => Manifest.FullId;
}
