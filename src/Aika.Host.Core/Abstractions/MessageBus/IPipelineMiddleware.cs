using Aika.Host.Core.Models.Messaging;

namespace Aika.Host.Core.Abstractions.MessageBus;

internal interface IPipelineMiddleware
{
    Task ExecuteAsync(MessageEnvelope envelope, CancellationToken cancellationToken, PiplineDelegate? next = default);
}
