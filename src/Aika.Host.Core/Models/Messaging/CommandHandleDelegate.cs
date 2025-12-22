namespace Aika.Host.Core.Models.Messaging;

internal delegate Task<object> CommandHandleDelegate(object command, CancellationToken cancellationToken);
