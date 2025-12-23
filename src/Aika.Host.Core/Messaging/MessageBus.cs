using Aika.Host.Core.Models;
using Aika.Host.Core.Models.Messaging;
using System.Threading.Channels;

namespace Aika.Host.Core.Messaging;

internal class MessageBus : IMessageBus
{
    public ChannelReader<MessageEnvelope> Messages => _messages.Reader;

    private readonly Channel<MessageEnvelope> _messages;

    public MessageBus(AikaHostOptions options)
    {
        var channelOptions = new BoundedChannelOptions(options.MessageBufferSize)
        {
            AllowSynchronousContinuations = false,
            SingleReader = false,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        };

        _messages = Channel.CreateBounded<MessageEnvelope>(channelOptions);
    }

    public Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken) where TEvent : IEvent
    {
        var envelope = MessageEnvelope.Event(@event, cancellationToken);
        return _messages.Writer.WriteAsync(envelope, cancellationToken).AsTask();
    }

    public Task<TResponse> SendAsync<TCommand, TResponse>(TCommand command, CancellationToken cancellationToken) where TCommand : ICommand<TResponse>
    {
        var envelope = MessageEnvelope.Command<TCommand, TResponse>(command, cancellationToken);
        _messages.Writer.TryWrite(envelope);

        return envelope.GetTypedTask<TResponse>()!;
    }
}
