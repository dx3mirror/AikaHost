namespace Aika.Host.Core.Models.Messaging;

public delegate Task PipelineDelegate(MessageEnvelope envelope, CancellationToken cancellationToken, PipelineDelegate? next = null);