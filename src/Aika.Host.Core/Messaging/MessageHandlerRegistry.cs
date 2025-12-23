using Aika.Host.Core.Abstractions.MessageBus;
using System.Collections.Concurrent;
using System.Reflection;

namespace Aika.Host.Core.Messaging;

/// <summary>
/// Thread-safe registry for message handlers.
/// Plugins register their handlers during <c>InitAsync</c>.
/// The router uses this registry at runtime to build delegates and dispatch messages.
/// </summary>
internal sealed class MessageHandlerRegistry : IHandlerRegistrator
{
    private readonly ConcurrentDictionary<string, (Type CommandType, Type ResponseType)> _commandHandlers = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ConcurrentBag<(Type EventType, Type HandlerType)>> _eventHandlers = new(StringComparer.Ordinal);

    public IHandlerRegistrator RegisterCommandHandler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse>, new()
    {
        return RegisterCommandHandler(typeof(TCommand), typeof(TResponse));
    }

    public IHandlerRegistrator RegisterCommandHandler(Type commandType, Type responseType)
    {
        ArgumentNullException.ThrowIfNull(commandType);
        ArgumentNullException.ThrowIfNull(responseType);

        var commandTypeProperty = commandType.GetProperty(nameof(ICommand<object>.CommandType))
            ?? throw new InvalidOperationException($"Type '{commandType.Name}' must have static CommandType property");

        var command = Activator.CreateInstance(commandType)
            ?? throw new InvalidOperationException($"Failed to create instance type {commandType.Name}");

        var commandTypeKey = commandTypeProperty.GetValue(command) as string;
        if (string.IsNullOrWhiteSpace(commandTypeKey))
        {
            throw new InvalidOperationException("CommandType cannot be null");
        }

        _commandHandlers.AddOrUpdate(
            commandTypeKey,
            _ => (commandType, responseType),
            (key, _) => throw new InvalidOperationException($"Command handler for {key} already exists"));

        return this;
    }

    public IHandlerRegistrator RegisterEventHandler<TEvent, THandler>()
        where TEvent : IEvent, new()
    {
        return RegisterEventHandler(typeof(TEvent), typeof(THandler));
    }

    public IHandlerRegistrator RegisterEventHandler(Type eventType, Type handlerType)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        ArgumentNullException.ThrowIfNull(handlerType);

        var eventTypeProperty = typeof(IEvent)
            .GetProperty(nameof(IEvent.EventType))
            ?? throw new InvalidOperationException($"Type '{eventType.Name}' must have static EventType property");

        var @event = Activator.CreateInstance(eventType)
            ?? throw new InvalidOperationException($"Failed to create {handlerType.Name} instance");

        var eventKey = eventTypeProperty.GetValue(@event) as string;
        if (string.IsNullOrWhiteSpace(eventKey))
        {
            throw new InvalidOperationException("EventType cannot be null");
        }

        var bag = _eventHandlers.GetOrAdd(eventKey, _ => []);
        bag.Add((eventType, handlerType));

        return this;
    }

    public bool TryGetCommandHandler(string key, out Type commandType, out Type responseType)
    {
        if (_commandHandlers.TryGetValue(key, out var item))
        {
            commandType = item.CommandType;
            responseType = item.ResponseType;
            return true;
        }

        commandType = typeof(object);
        responseType = typeof(object);
        return false;
    }

    public bool TryGetEventHandlers(string key, out (Type EventType, Type HandlerType)[] handlers)
    {
        if (_eventHandlers.TryGetValue(key, out var bag))
        {
            handlers = bag.ToArray();
            return true;
        }

        handlers = [];
        return false;
    }
}


