using Aika.Host.Core.Models.Messaging;

namespace Aika.Host.Core.Abstractions.MessageBus;

public interface IBusPipelineMiddleware
{
    Task ExecuteAsync(MessageEnvelope envelope, CancellationToken cancellationToken, PipelineDelegate next);
}
