using Aika.Host.Core.Models.Messaging;

namespace Aika.Host.Core.Abstractions.MessageBus;

internal interface IBusPipline
{
    Task ExecuteAsync(MessageEnvelope envelope, PipelineDelegate end, CancellationToken cancellationToken);
}
