using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Models.Messaging;

namespace Aika.Host.Core.Messaging;

internal class BusPipline : IBusPipline
{
    private readonly PipelineDelegate _pipeline;

    public BusPipline(IBusPipelineMiddleware[] milddlewares)
    {
        _pipeline = BuildPipeline(milddlewares);
    }

    private static PipelineDelegate BuildPipeline(IBusPipelineMiddleware[] middlewares)
    {
        if (middlewares.Length == 0)
            return (env, ct, end) => end!(env, ct);

        return (env, ct, end) =>
        {
            var current = end!;
            for (var i = middlewares.Length - 1; i >= 0; i--)
            {
                var next = current;
                var middleware = middlewares[i];

                current = (env, ct, _) => middleware.ExecuteAsync(env, ct, next);
            }

            return current(env, ct);
        };
    }

    public async Task ExecuteAsync(MessageEnvelope envelope, PipelineDelegate end, CancellationToken cancellationToken)
    {
        await _pipeline(envelope, cancellationToken, end);
    }
}
