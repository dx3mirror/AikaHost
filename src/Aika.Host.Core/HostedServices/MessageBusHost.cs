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
        _logger.LogInformation("Run {N} message workers", _maxDegreeOfParallelism);

        var workers = new Task[_maxDegreeOfParallelism];
        for (var i = 0; i < workers.Length; i++)
        {
            workers[i] = InternalExecuteAsync(workerId: i, stoppingToken);
        }

        try
        {
            await Task.WhenAll(workers).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            //skipped
        }
    }

    private async Task InternalExecuteAsync(int workerId, CancellationToken stoppingToken)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Message worker {WorkerId} started", workerId);
        }

        await foreach (var envelope in _messageBus.Messages.ReadAllAsync(stoppingToken).ConfigureAwait(false))
        {
            CancellationToken effectiveToken = stoppingToken;
            CancellationTokenSource? linkedCts = null;

            try
            {
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Worker {WorkerId} received {Kind} '{MessageType}'", workerId, envelope.Kind, envelope.MessageType);
                }

                if (envelope.CancellationToken.CanBeCanceled &&
                    envelope.CancellationToken != stoppingToken)
                {
                    linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                        stoppingToken,
                        envelope.CancellationToken);

                    effectiveToken = linkedCts.Token;
                }

                await _pipline.ExecuteAsync(
                        envelope: envelope,
                        end: (env, ct, _) => _router.RouteAsync(env, ct),
                        cancellationToken: effectiveToken)
                    .ConfigureAwait(false);

                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Worker {WorkerId} routed '{MessageType}'", workerId, envelope.MessageType);
                }
            }
            catch (OperationCanceledException) when (effectiveToken.IsCancellationRequested)
            {
                //skipped
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning(
                        ex,
                        "Exception was thrown while routing message {MessageType}",
                        envelope.MessageType);
                }
            }
            finally
            {
                linkedCts?.Dispose();
            }
        }

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Message worker {WorkerId} stopped", workerId);
        }
    }
}
