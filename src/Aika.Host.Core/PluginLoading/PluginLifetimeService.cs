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
    private readonly ConcurrentDictionary<string, (LoadedPluginInfo plugin, Task task, CancellationTokenSource cts)> _runningPlugins = [];

    public Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var plugin in _registry.GetAll())
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            var task = Task.Run(
                async () =>
                {
                    try
                    {
                        plugin.PluginState = PluginState.Running;
                        await plugin.PluginInstance.RunAsync(_services, cts.Token);
                    }
                    catch (TaskCanceledException)
                    {
                        _logger.LogInformation("Plugin {Plugin} was cancelled", plugin);
                    }
                    catch (Exception ex)
                    {
                        plugin.PluginState = PluginState.Failed;
                        _logger.LogError(ex, "Plugin {Plugin} failed", plugin);
                    }
                },
                cts.Token
            );

            _runningPlugins.TryAdd(plugin.Manifest.Id, (plugin, task, cts));
        }

        _logger.LogInformation("All plugins running");
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        var snapshot = _runningPlugins.ToArray().Select(kvp => kvp.Value);
        foreach (var (_, _, cts) in snapshot)
        {
            cts.Cancel();
        }

        var tasks = snapshot.Select(p => p.task).ToArray();
        var completedTask = await Task.WhenAny(
            Task.WhenAll(tasks),
            Task.Delay(Timeout.Infinite, cancellationToken)
        );

        var stopTasks = snapshot.Select(async p =>
        {
            var plugin = p.plugin;
            try
            {
                plugin.PluginState = PluginState.Stopping;
                await plugin.PluginInstance.StopAsyc(_services, cancellationToken);
                plugin.PluginState = PluginState.Stopped;
            }
            catch (Exception ex)
            {
                plugin.PluginState = PluginState.Failed;
                _logger.LogError(ex, "Plugin {Plugin} stoping failed", plugin);
            }
        }).ToArray();

        foreach (var (_, _, cts) in snapshot)
        {
            cts.Dispose();
        }

        await Task.WhenAll(stopTasks);
    }
}
