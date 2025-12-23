using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Models.Messaging;
using System.Diagnostics;

namespace Aika.Host.BusMiddlewares;

public class MetricsMiddleware(ILogger<MetricsMiddleware> logger) : IBusPipelineMiddleware
{
    public async Task ExecuteAsync(MessageEnvelope envelope, CancellationToken cancellationToken, PipelineDelegate next)
    {
        var sw = new Stopwatch();
        
        sw.Start();
        await next(envelope, cancellationToken);
        sw.Stop();

        logger.LogInformation("Finish processing {msg} in {time} ms", envelope.MessageType, sw.ElapsedMilliseconds);
    }
}
