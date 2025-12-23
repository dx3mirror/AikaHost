using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Aika.Host.Core.PluginLoading;

internal class PluginLifetimeService(IPluginRegistry registry, IServiceProvider services, ILogger<PluginLifetimeService> logger) : IPluginLifetimeService
{
    private readonly IPluginRegistry _registry = registry;
    private readonly IServiceProvider _services = services;
    private readonly ILogger<PluginLifetimeService> _logger = logger;
    private readonly ConcurrentDictionary<string, RunningPlugin> _runningPlugins = [];

    private volatile int _started;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            throw new InvalidOperationException("Plugin lifetime service has already started.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var plugins = _registry.GetAll();
        if (plugins.Count == 0)
        {
            _logger.LogInformation("No plugins to run");
            return Task.CompletedTask;
        }

        foreach (var plugin in plugins)
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            _logger.LogInformation("Starting plugin run: {PluginId}. CurrentState={State}", plugin.Manifest.FullId, plugin.PluginState);

            var runTask = RunPluginAsync(plugin, cts.Token);
            var running = new RunningPlugin(plugin, runTask, cts);

            if (!_runningPlugins.TryAdd(plugin.Manifest.Id, running))
            {
                cts.Cancel();
                cts.Dispose();

                _logger.LogWarning(
                    "Plugin {PluginId} is already running. Skipping duplicate start.",
                    plugin.Manifest.Id);
            }
        }

        _logger.LogInformation("Started {Count} plugin(s)", _runningPlugins.Count);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var snapshot = _runningPlugins.ToArray().Select(kvp => kvp.Value).ToArray();
        if (snapshot.Length == 0)
        {
            _logger.LogInformation("No running plugins to stop");
            return;
        }

        _logger.LogInformation("Stopping {Count} plugin(s)...", snapshot.Length);

        foreach (var running in snapshot)
        {
            _logger.LogInformation("Stop requested: {PluginId}. CurrentState={State}", running.Plugin.Manifest.FullId, running.Plugin.PluginState);
            running.Cancellation.Cancel();
        }

        var stopTasks = snapshot.Select(r => StopPluginAsync(r.Plugin, cancellationToken)).ToArray();

        // Ensure StopAsyc is requested for all plugins, then wait for completion (or host cancellation).
        await Task.WhenAny(
            Task.WhenAll(stopTasks),
            Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)
        ).ConfigureAwait(false);

        var runTasks = snapshot.Select(r => r.RunTask).ToArray();
        await Task.WhenAny(
            Task.WhenAll(runTasks),
            Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken)
        ).ConfigureAwait(false);

        foreach (var running in snapshot)
        {
            _runningPlugins.TryRemove(running.Plugin.Manifest.Id, out _);
            running.Cancellation.Dispose();
        }

        _logger.LogInformation("Plugins stop requested. Remaining running: {Count}", _runningPlugins.Count);
    }

    private async Task RunPluginAsync(LoadedPluginInfo plugin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plugin);

        try
        {
            plugin.PluginState = PluginState.Running;
            _logger.LogInformation("Plugin RunAsync started: {PluginId}. State={State}", plugin.Manifest.FullId, plugin.PluginState);
            await plugin.PluginInstance.RunAsync(_services, cancellationToken).ConfigureAwait(false);

            // If RunAsync returns normally, the plugin ended its work without exception.
            // Keep state as Running for now; StopAsync will move it to Stopped.
            _logger.LogInformation("Plugin RunAsync finished: {PluginId}. State={State}", plugin.Manifest.FullId, plugin.PluginState);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Plugin {PluginId} run cancelled", plugin.Manifest.FullId);
        }
        catch (Exception ex)
        {
            plugin.PluginState = PluginState.Failed;
            _logger.LogError(ex, "Plugin {PluginId} failed during RunAsync", plugin.Manifest.FullId);
        }
    }

    private async Task StopPluginAsync(LoadedPluginInfo plugin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plugin);

        try
        {
            plugin.PluginState = PluginState.Stopping;
            _logger.LogInformation("Plugin StopAsyc started: {PluginId}. State={State}", plugin.Manifest.FullId, plugin.PluginState);
            await plugin.PluginInstance.StopAsyc(_services, cancellationToken).ConfigureAwait(false);
            plugin.PluginState = PluginState.Stopped;
            _logger.LogInformation("Plugin stopped: {PluginId}. State={State}", plugin.Manifest.FullId, plugin.PluginState);
        }
        catch (OperationCanceledException)
        {
            plugin.PluginState = PluginState.Failed;
            throw;
        }
        catch (Exception ex)
        {
            plugin.PluginState = PluginState.Failed;
            _logger.LogError(ex, "Plugin {PluginId} stopping failed", plugin.Manifest.FullId);
        }
    }

    private readonly record struct RunningPlugin(LoadedPluginInfo Plugin, Task RunTask, CancellationTokenSource Cancellation);
}
