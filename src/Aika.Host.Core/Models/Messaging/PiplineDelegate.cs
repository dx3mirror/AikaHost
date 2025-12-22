namespace Aika.Host.Core.Models.Messaging;

internal delegate Task PiplineDelegate(MessageEnvelope envelope, CancellationToken cancellationToken);