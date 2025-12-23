using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Host;
using Aika.Host.Core.HostedServices;
using Aika.Host.Core.Messaging;
using Aika.Host.Core.Models;
using Aika.Host.Core.PluginLoading;
using Aika.Host.Core.PluginLoading.PluginLoadFailStrategies;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NuGet.Versioning;
using System.ComponentModel;

namespace Aika.Host.Core.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddAikaBusPipline(this IServiceCollection services, Action<IBusPiplineBuilder> pipline)
    {
        ArgumentNullException.ThrowIfNull(pipline, nameof(pipline));

        var builder = new BusPiplineBuilder(services);
        pipline(builder);

        services.AddSingleton(builder.Build());
        return services;
    }

    public async static Task<IServiceCollection> AddAikaPluginsAsync(this IServiceCollection services, IConfiguration configuration, CancellationToken cancellationToken)
    {
        services.AddHostOptions(configuration);

        services.AddPluginLoadingCore();
        services.AddPluginLoadingStrategies();
        services.AddPluginDiscovery();
        services.AddPluginInstanceManagement();
        services.AddPluginLifetimeHost();
        services.AddMessageBus();

        using var bootstrapServices = services.BuildServiceProvider();
        var loader = new AikaPluginLoader(bootstrapServices, services);
        await loader.LoadAikaPluginsAsync(cancellationToken);

        return services;
    }

    private static AikaHostOptions AddHostOptions(this IServiceCollection services, IConfiguration configuration)
    {
        TypeDescriptor.AddAttributes(typeof(NuGetVersion), new TypeConverterAttribute(typeof(NuGetVersionTypeConverter)));

        var hostOptions = configuration.GetSection(AikaHostOptions.SectionKey).Get<AikaHostOptions>() 
            ?? throw new InvalidOperationException($"Failed to get configuration section {AikaHostOptions.SectionKey}");

        services.AddSingleton<AikaHostOptions>(hostOptions);
        return hostOptions;
    }

    private static void AddPluginLoadingCore(this IServiceCollection services)
    {
        services.AddTransient<IPluginLoader, InProcessPluginLoader>();
        services.AddTransient<IPluginLoaderFactory, PluginLoaderFactory>();
        services.AddTransient<IPluginDependencyResolver, PluginDependencyResolver>();

        services.AddTransient<PluginLoadOrchestrator>();
        services.AddTransient<PluginInstanceCreationOrchestrator>();
        services.AddTransient<PluginInitiationOrchestrator>();
    }

    private static void AddPluginLoadingStrategies(this IServiceCollection services)
    {
        services.AddSingleton<IPluginLoadFailStrategy, ThrowExceptionWhenLoadFailStrategy>();
    }

    private static void AddPluginDiscovery(this IServiceCollection services)
    {
        services.AddTransient<IManifestDiscovery, ManifestDiscovery>();
    }

    private static void AddPluginInstanceManagement(this IServiceCollection services)
    {
        services.AddSingleton<InProcessPluginInstanceFactory>();
        services.AddTransient<IPluginInstanceFactoryRegistry, PluginInstanceFactoryRegistry>(sp =>
        {
            var registry = new PluginInstanceFactoryRegistry(sp);
            registry.RegisterFactory<InProcessPluginInstanceFactory>(PluginLoadType.InProcess);

            return registry;
        });
    }

    private static void AddPluginLifetimeHost(this IServiceCollection services)
    {
        services.AddHostedService<PluginsHost>();
        services.AddSingleton<IPluginLifetimeService, PluginLifetimeService>();
    }

    private static void AddMessageBus(this IServiceCollection services)
    {
        services.AddHostedService<MessageBusHost>();
        services.AddSingleton<MessageBus>();
        services.AddSingleton<IMessageBus>(sp => sp.GetRequiredService<MessageBus>());
        services.AddSingleton<MessageRouter>();
        services.AddSingleton<IMessageRouter>(sp => sp.GetRequiredService<MessageRouter>());
        services.AddSingleton<IHandlerRegistrator>(sp => sp.GetRequiredService<MessageRouter>());
    }
}

