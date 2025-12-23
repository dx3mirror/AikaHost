using Aika.Host.Core.Abstractions.PluginLoading;
using Microsoft.Extensions.DependencyInjection;

namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Registers <see cref="IPluginRegistry"/> into host DI after plugins have been loaded/initialized.
/// </summary>
internal sealed class RegisterPluginRegistryMiddleware : IPluginLoadingMiddleware
{
    public string StageName => "RegisterPluginRegistry";

    public Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (context.LoadingResult is null)
        {
            throw new InvalidOperationException("LoadingResult has not been set by previous middleware.");
        }

        var registry = new PluginRegistry(context.LoadingResult.SuccessfullLoaded);

        for (var i = context.ServiceDescriptors.Count - 1; i >= 0; i--)
        {
            if (context.ServiceDescriptors[i].ServiceType == typeof(IPluginRegistry))
            {
                context.ServiceDescriptors.RemoveAt(i);
            }
        }

        context.ServiceDescriptors.AddSingleton<IPluginRegistry>(registry);

        return next(context);
    }
}


