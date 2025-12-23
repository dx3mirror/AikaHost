using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Reflection;

namespace Aika.Host.Core.Messaging;

/// <inheritdoc/>
internal class MessageRouter(IServiceProvider serviceProvider, MessageHandlerRegistry registry, ILogger<MessageRouter> logger) :
    IMessageRouter
{
    private static readonly MethodInfo BuildCommandHandlerMethod = typeof(MessageRouter)
        .GetMethod(nameof(BuildCommandHandler), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo BuildEventHandlerMethod = typeof(MessageRouter)
        .GetMethod(nameof(BuildEventHandlers), BindingFlags.NonPublic | BindingFlags.Static)!;
    
    private readonly ConcurrentDictionary<string, CommandHandleDelegate> _commandHandlers = [];
    private readonly ConcurrentDictionary<string, EventHandlerDelegate[]> _eventHandlers = [];
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly MessageHandlerRegistry _registry = registry;
    private readonly ILogger<MessageRouter> _logger = logger;

    /// <inheritdoc/>
    public Task RouteAsync(MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        return envelope.Kind switch
        {
            MessageKind.Event => HandleEventAsync(envelope, cancellationToken),
            MessageKind.Command => HandleCommandAsync(envelope, cancellationToken),
            _ => throw new NotImplementedException()
        };
    }

    private async Task HandleEventAsync(MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var handlers = _eventHandlers.GetOrAdd(
            envelope.MessageType,
            key =>
            {
                if (!_registry.TryGetEventHandlers(key, out var handlers))
                {
                    _logger.LogError("No registered event handlers found for {key}", key);
                    throw new InvalidOperationException($"No registered event handlers found for {key}");
                }

                var result = new EventHandlerDelegate[handlers.Length];
                foreach (var (i, handler) in handlers.Index())
                {
                    var factory = (Func<IServiceProvider, object, CancellationToken, Task>)BuildEventHandlerMethod
                        .MakeGenericMethod(handler.EventType)
                        .Invoke(null, [handler.HandlerType])!;

                    result[i] = (@event, ct) => factory(_serviceProvider, @event, ct);
                }

                return result;
            }
        );
       
        var tasks = handlers.Select(async handler => 
        {
            try
            {
                await handler(envelope.Payload, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to invoke handler: {Msg}", ex.Message);
            }
        }).ToArray();

        await Task.WhenAll(tasks);
    }

    private static Func<IServiceProvider, object, CancellationToken, Task> BuildEventHandlers<TEvent>(Type handlerType)
        where TEvent : IEvent
    {
        var method = typeof(IEventHandler<TEvent>)
            .GetMethod(nameof(IEventHandler<>.HandleAsync))
            ?? throw new InvalidOperationException("Failed to get HandleAsync method");

        var typed = method.CreateDelegate<Func<IEventHandler<TEvent>, TEvent, CancellationToken, Task>>();

        return async (rootProvider, rawEvent, cancellationToken) =>
        {
            await using var scope = rootProvider.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService(handlerType) as IEventHandler<TEvent>
                ?? throw new InvalidOperationException($"Failed to cast {handlerType.Name} to {typeof(IEventHandler<TEvent>).Name}");

            await typed(handler, (TEvent)rawEvent, cancellationToken);
        };
    }

    private async Task HandleCommandAsync(MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var handler = _commandHandlers.GetOrAdd(
            envelope.MessageType,
            key =>
            {
                if (!_registry.TryGetCommandHandler(key, out var commandType, out var responseType))
                {
                    _logger.LogError("No registered command handler found for {key}", key);
                    throw new InvalidOperationException($"No registered command handlers found for {key}");
                }

                var method = BuildCommandHandlerMethod
                    .MakeGenericMethod(commandType, responseType);

                var factory = (Func<IServiceProvider, object, CancellationToken, Task<object>>)
                    (method.Invoke(null, []) ?? throw new InvalidOperationException("Failed to get factory method for handler."));

                return (command, ct) => factory(_serviceProvider, command, ct);
            }
        );

        try
        {
            var result = await handler(envelope.Payload, cancellationToken);
            envelope.SetResult(result);
        }
        catch (Exception ex)
        {
            envelope.SetFailure(ex);
        }
    }

    private static Func<IServiceProvider, object, CancellationToken, Task<object?>> BuildCommandHandler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse>
    {
        var handlerInterface = typeof(ICommandHandler<TCommand, TResponse>);

        var method = handlerInterface.GetMethod(
            nameof(ICommandHandler<,>.HandleAsync),
            BindingFlags.Instance | BindingFlags.Public
        )
        ?? throw new InvalidOperationException("HandleAsync method not found");

        var typed = method.CreateDelegate<Func<ICommandHandler<TCommand, TResponse>, TCommand, CancellationToken, Task<TResponse>>>();

        return async (rootProvider, rawCommand, cancellationToken) =>
        {
            await using var scope = rootProvider.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();

            var result = await typed(handler, (TCommand)rawCommand, cancellationToken).ConfigureAwait(false);
            return result!;
        };
    }
}
