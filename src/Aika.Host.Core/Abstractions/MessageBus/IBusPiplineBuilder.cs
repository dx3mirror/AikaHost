namespace Aika.Host.Core.Abstractions.MessageBus;

public interface IBusPiplineBuilder
{
    IBusPiplineBuilder AddPipe<TPipe>() where TPipe: IBusPipelineMiddleware;
}
