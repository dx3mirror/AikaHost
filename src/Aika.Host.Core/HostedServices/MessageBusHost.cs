using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Messaging;
using Aika.Host.Core.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.HostedServices;

internal class MessageBusHost :
    BackgroundService
{
    private readonly MessageBus _messageBus;
    private readonly IMessageRouter _router;
    private readonly IBusPipline _pipline;
    private readonly ILogger<MessageBusHost> _logger;
    private readonly int _maxDegreeOfParallelism;

    public MessageBusHost(
        MessageBus messageBus,
        IMessageRouter router,
        ILogger<MessageBusHost> logger,
        IBusPipline pipline,
        AikaHostOptions options)
    {
        _messageBus = messageBus;
        _router = router;
        _logger = logger;
        _pipline = pipline;
        _maxDegreeOfParallelism = options.MessageWorkersCount;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _logger.LogInformation("Run {n} message workers", _maxDegreeOfParallelism);

            var tasks = Enumerable
                .Range(0, _maxDegreeOfParallelism)
                .Select(_ => InternalExecuteAsync(stoppingToken))
                .ToArray();

            await Task.WhenAll(tasks);
        }
        catch (TaskCanceledException)
        {
        }
    }

    private async Task InternalExecuteAsync(CancellationToken cancellationToken)
    {
        await foreach (var envelope in _messageBus.Messages.ReadAllAsync(cancellationToken))
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, envelope.CancellationToken);
            try
            {
                await _pipline.ExecuteAsync(
                    envelope: envelope,
                    end: (env, ct, _) => _router.RouteAsync(env, ct),
                    cancellationToken: cts.Token
                );
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Some exceptin was throwing while routing message {msg}", envelope.MessageType);
            }
        }
    }
}
