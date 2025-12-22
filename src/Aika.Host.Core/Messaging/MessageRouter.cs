using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Models.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices.Marshalling;

namespace Aika.Host.Core.Messaging;

/// <inheritdoc/>
internal class MessageRouter(IServiceProvider serviceProvider, ILogger<MessageRouter> logger) :
    IMessageRouter,
    IHandlerRegistrator
{
    private static readonly MethodInfo BuildCommandHandlerMethod = typeof(MessageRouter)
        .GetMethod(nameof(BuildCommandHandler), BindingFlags.NonPublic | BindingFlags.Static)!;

    private static readonly MethodInfo BuildEventHandlerMethod = typeof(MessageRouter)
        .GetMethod(nameof(BuildEventHandlers), BindingFlags.NonPublic | BindingFlags.Static)!;
    
    private static readonly ConcurrentDictionary<string, (Type CommandType, Type ResponseType)> CommandHandlerRegistrations = [];
    private static readonly ConcurrentDictionary<string, ConcurrentBag<(Type EventType, Type HandlerType)>> EventHandlerRegistrations = [];

    private readonly ConcurrentDictionary<string, CommandHandleDelegate> _commandHandlers = [];
    private readonly ConcurrentDictionary<string, EventHandlerDelegate[]> _eventHandlers = [];
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly ILogger<MessageRouter> _logger = logger;

    public IHandlerRegistrator RegisterCommandHandler<TCommand, TResponse>() 
        where TCommand : ICommand<TResponse>, new()
        => RegisterCommandHandler(typeof(TCommand), typeof(TResponse));

    /// <inheritdoc/>
    public IHandlerRegistrator RegisterCommandHandler(Type commandType, Type responseType)
    {
        var commandTypeProperty = commandType.GetProperty(nameof(ICommand<>.CommandType))
            ?? throw new InvalidOperationException($"Type '{commandType.Name}' must have static CommandType property");

        var command = Activator.CreateInstance(commandType)
            ?? throw new InvalidOperationException($"Failed to create instance type {commandType.Name}");

        var commandTypeKey = commandTypeProperty.GetValue(command) as string
            ?? throw new InvalidOperationException("CommandType cannot be null");

        CommandHandlerRegistrations.AddOrUpdate(
            commandTypeKey,
            _ => (commandType, responseType),
            (key, _) => throw new InvalidOperationException($"Command handler for {key} already exists")
        );

        return this;
    }

    /// <inheritdoc/>
    public IHandlerRegistrator RegisterEventHandler<TEvent, THandler>()
        where TEvent : IEvent, new()
        => RegisterEventHandler(typeof(TEvent), typeof(THandler));

    /// <inheritdoc/>
    public IHandlerRegistrator RegisterEventHandler(Type eventType, Type handlerType)
    {
        //var handlerType = typeof(IEventHandler<>)
        //    .MakeGenericType(eventType);

        var eventTypeProperty = typeof(IEvent)
            .GetProperty(nameof(IEvent.EventType))
            ?? throw new InvalidOperationException($"Type '{eventType.Name}' must have static CommandType property");

        var @event = Activator.CreateInstance(eventType)
            ?? throw new InvalidOperationException($"Failed to create {handlerType.Name} instance");

        var eventKey = eventTypeProperty.GetValue(@event) as string
            ?? throw new InvalidOperationException("EventType cannot be null");

        var bag = EventHandlerRegistrations.GetOrAdd(eventKey, []);

        bag.Add((eventType, handlerType));

        return this;
    }

    /// <inheritdoc/>
    public Task RouteAsync(MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, envelope.CancellationToken);

        return envelope.Kind switch
        {
            MessageKind.Event => HandleEventAsync(envelope, cts.Token),
            MessageKind.Command => HandleCommandAsync(envelope, cts.Token),
            _ => throw new NotImplementedException()
        };
    }

    private async Task HandleEventAsync(MessageEnvelope envelope, CancellationToken cancellationToken)
    {
        var handlers = _eventHandlers.GetOrAdd(
            envelope.MessageType,
            key =>
            {
                if (EventHandlerRegistrations.TryGetValue(key, out var handlers) is false)
                {
                    _logger.LogError("No registered event handlers found for {key}", key);
                    throw new InvalidOperationException($"No registered command handlers found for {key}");
                }

                var result = new EventHandlerDelegate[handlers.Count];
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
            catch (Exception)
            {
                
            }
        }).ToArray();

        await Task.WhenAll(tasks);
    }

    private static Func<IServiceProvider, object, CancellationToken, Task> BuildEventHandlers<TEvent>(Type handlerType)
        where TEvent : IEvent
    {
        var mehthod = typeof(IEventHandler<TEvent>)
            .GetMethod(nameof(IEventHandler<>.HandleAsync))
            ?? throw new InvalidOperationException("Failed to get HandleAsync method");

        var typed = mehthod.CreateDelegate<Func<IEventHandler<TEvent>, TEvent, CancellationToken, Task>>();

        return async (rootProvider, rawEvent, cancellationToken) =>
        {
            await using var scope = rootProvider.CreateAsyncScope();
            var handler = rootProvider.GetRequiredService(handlerType) as IEventHandler<TEvent>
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
                if (CommandHandlerRegistrations.TryGetValue(key, out var registered) is false)
                {
                    _logger.LogError("No registered command handler found for {key}", key);
                    throw new InvalidOperationException($"No registered command handlers found for {key}");
                }

                var method = BuildCommandHandlerMethod
                    .MakeGenericMethod(registered.CommandType, registered.ResponseType);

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
