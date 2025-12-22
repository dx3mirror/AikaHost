using Aika.Host.Core.Enums;

namespace Aika.Host.Core.Models.Messaging;

internal class MessageEnvelope
{
    public MessageKind Kind { get; private set; }
    public object Payload { get; private set; } = null!;
    public Type MessageClrType { get; private set; } = null!;
    public Type? ResponseClrType { get; private set; }
    public string MessageType { get; private set; } = null!;
    public string? SenderId { get; private set; }
    public CancellationToken CancellationToken { get; private set; }

    private readonly TaskCompletionSource<object?>? _tcs;

    private MessageEnvelope(
        MessageKind kind, 
        object payload, 
        Type messageClrType, 
        Type? responseClrType, 
        string messageType, 
        string? senderId, 
        TaskCompletionSource<object?>? taskCompletionSource,
        CancellationToken cancellationToken)
    {
        Kind = kind;
        Payload = payload;
        MessageClrType = messageClrType;
        ResponseClrType = responseClrType;
        MessageType = messageType;
        SenderId = senderId;
        CancellationToken = cancellationToken;
        _tcs = taskCompletionSource;
    }

    public static MessageEnvelope Event<TEvent>(TEvent payload, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        return new MessageEnvelope(
            MessageKind.Event,
            payload,
            typeof(TEvent),
            null,
            payload.EventType,
            null,
            null,
            cancellationToken
        );
    }

    public static MessageEnvelope Command<TCommand, TResonse>(TCommand command, CancellationToken cancellationToken)
        where TCommand : ICommand<TResonse>
    {
        var tcs = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

        return new MessageEnvelope(
            MessageKind.Command,
            command,
            typeof(TCommand),
            typeof(TResonse),
            command.CommandType, 
            command.SenderId,
            tcs,
            cancellationToken
        );
    }

    public async Task<TResult?> GetTypedTask<TResult>()
        => (TResult?)await _tcs!.Task;

    public void SetResult(object? result)
        => _tcs!.SetResult(result);

    public void SetFailure(Exception exception)
        => _tcs!.SetException(exception);
}
