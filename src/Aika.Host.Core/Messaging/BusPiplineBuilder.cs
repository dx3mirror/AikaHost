using Aika.Host.Core.Abstractions.MessageBus;
using Microsoft.Extensions.DependencyInjection;

namespace Aika.Host.Core.Messaging;

internal class BusPiplineBuilder(IServiceCollection services) : IBusPiplineBuilder
{
    private readonly List<Type> _piplineMiddlewareTypes = [];
    private readonly IServiceCollection _services = services;

    public IBusPiplineBuilder AddPipe<TPipe>() 
        where TPipe : IBusPipelineMiddleware
    {
        var type = typeof(TPipe);
        _piplineMiddlewareTypes.Add(type);
        _services.AddSingleton(type);

        return this;
    }

    internal IBusPipline Build()
    {
        using var serviceProvider = _services.BuildServiceProvider();
        var middlewares = new IBusPipelineMiddleware[_piplineMiddlewareTypes.Count];

        foreach (var (i, type) in _piplineMiddlewareTypes.Index())
        {
            middlewares[i] = (serviceProvider.GetRequiredService(type) as IBusPipelineMiddleware)!;
        }

        return new BusPipline(middlewares);
    }
}
