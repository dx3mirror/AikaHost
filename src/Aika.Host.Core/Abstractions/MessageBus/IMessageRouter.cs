using Aika.Host.Core.Models.Messaging;

namespace Aika.Host.Core.Abstractions.MessageBus;

/// <summary>
/// Defines a contract for routing messages through the message bus pipeline.
/// </summary>
internal interface IMessageRouter
{
    /// <summary>
    /// Routes the message envelope asynchronously through the appropriate handlers.
    /// </summary>
    /// <param name="envelope">The message envelope containing the message and metadata.</param>
    /// <param name="cancellationToken">Token for cancelling the operation.</param>
    /// <returns>A task representing the asynchronous routing operation.</returns>
    Task RouteAsync(MessageEnvelope envelope, CancellationToken cancellationToken);
}

