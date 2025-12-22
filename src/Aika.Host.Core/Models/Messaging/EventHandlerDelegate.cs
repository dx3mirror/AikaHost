namespace Aika.Host.Core.Models.Messaging;

internal delegate Task EventHandlerDelegate(object @event, CancellationToken cancellationToken);
