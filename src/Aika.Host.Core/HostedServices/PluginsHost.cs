using Aika.Host.Core.Abstractions.PluginLoading;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.HostedServices;

internal class PluginsHost(ILogger<PluginsHost> logger, IPluginLifetimeService lifeTimeService) : IHostedService
{
    private readonly ILogger<PluginsHost> _logger = logger;
    private readonly IPluginLifetimeService _lifeTimeService = lifeTimeService;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Run plugins...");
        return _lifeTimeService.StartAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stop plugins...");
        return _lifeTimeService.StopAsync(cancellationToken);
     }
}
