using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Messaging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.HostedServices;

internal class MessageBusHost(MessageBus messageBus, IMessageRouter router, ILogger<MessageBusHost> logger) : BackgroundService
{
    private readonly MessageBus _messageBus = messageBus;
    private readonly IMessageRouter _router = router;
    private readonly ILogger<MessageBusHost> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var envelop in _messageBus.Messages.ReadAllAsync(stoppingToken))
        {
            try
            {
                await _router.RouteAsync(envelop, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Some exceptin was throwing while routing message {msg}", envelop.MessageType);
            }
        }
    }
}
