namespace Aika.Host.Core.Abstractions.PluginLoading;

public interface IPluginLifetimeService
{
    public Task StartAsync(CancellationToken cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken);
}