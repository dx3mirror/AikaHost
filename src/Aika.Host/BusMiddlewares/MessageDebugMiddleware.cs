using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Models.Messaging;
using System.Text.Json;

namespace Aika.Host.BusMiddlewares;

public class MessageDebugMiddleware(ILogger<MessageDebugMiddleware> logger) : IBusPipelineMiddleware
{
    public async Task ExecuteAsync(MessageEnvelope envelope, CancellationToken cancellationToken, PipelineDelegate next)
    {
        //var payload = JsonSerializer.Serialize(envelope.Payload);
        logger.LogInformation("{kind} '{type}': {@paylaod}", envelope.Kind, envelope.MessageType, envelope.Payload);
        
        await next(envelope, cancellationToken);
    }
}
