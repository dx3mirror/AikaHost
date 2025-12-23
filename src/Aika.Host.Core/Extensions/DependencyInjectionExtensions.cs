using Aika.Host.Core.Abstractions.MessageBus;
using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Enums;
using Aika.Host.Core.Host;
using Aika.Host.Core.HostedServices;
using Aika.Host.Core.Messaging;
using Aika.Host.Core.Models;
using Aika.Host.Core.PluginLoading;
using Aika.Host.Core.PluginLoading.Pipeline;
using Aika.Host.Core.PluginLoading.Pipeline.Middlewares;
using Aika.Host.Core.PluginLoading.PluginLoadFailStrategies;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var hostOptions = services.AddHostOptions(configuration);

        // IMPORTANT: plugin initialization registers message handlers before the host ServiceProvider is built.
        // We keep handler registrations in a shared registry instance, so both bootstrap pipeline and runtime router
        // observe the same handler set.
        var handlerRegistry = new MessageHandlerRegistry();
        services.TryAddSingleton(handlerRegistry);
        services.TryAddSingleton<IHandlerRegistrator>(handlerRegistry);

        // Runtime services (used after app.Build())
        services.AddPluginLifetimeHost();
        services.AddMessageBus();

        // Bootstrap container: a dedicated provider used only to execute plugin-loading pipeline.
        // This avoids building a ServiceProvider from the main IServiceCollection (anti-pattern).
        var bootstrap = new ServiceCollection();
        bootstrap.AddLogging();
        bootstrap.AddSingleton(hostOptions);
        bootstrap.AddSingleton(handlerRegistry);
        bootstrap.AddSingleton<IHandlerRegistrator>(handlerRegistry);

        bootstrap.AddPluginLoadingCore();
        bootstrap.AddPluginLoadingStrategies();
        bootstrap.AddPluginDiscovery();
        bootstrap.AddPluginInstanceManagement();

        using var bootstrapProvider = bootstrap.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        var pipeline = bootstrapProvider.GetRequiredService<PluginLoadingPipeline>();
        var context = new PluginLoadingContext(bootstrapProvider, services, hostOptions, cancellationToken);

        await pipeline.ExecuteAsync(context).ConfigureAwait(false);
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

        services.AddPluginLoadingPipeline();
    }

    private static void AddPluginLoadingPipeline(this IServiceCollection services)
    {
        // Observers
        services.AddSingleton<IPluginLoadingObserver, LoggingPluginLoadingObserver>();

        // Pipeline runner
        services.AddTransient<PluginLoadingPipeline>();

        // Middleware order is registration order (IMPORTANT!)
        // This is the definitive plugin-loading pipeline order.
        services.AddTransient<IPluginLoadingMiddleware, PluginFolderValidationMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, SharedContractsSetupMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, ManifestDiscoveryMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, DependencyResolutionMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, LoadPluginsMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, FailStrategyMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, CreateInstancesMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, InitPluginsMiddleware>();
        services.AddTransient<IPluginLoadingMiddleware, RegisterPluginRegistryMiddleware>();
    }

    private static void AddPluginLoadingStrategies(this IServiceCollection services)
    {
        services.AddSingleton<IPluginLoadFailStrategy>(sp =>
        {
            var options = sp.GetRequiredService<AikaHostOptions>();
            if (options.FailFastOnPluginLoadErrors)
            {
                return new ThrowExceptionWhenLoadFailStrategy();
            }

            return ActivatorUtilities.CreateInstance<LogAndContinueWhenLoadFailStrategy>(sp);
        });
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

        // Handler registry is the single source of truth for all handler registrations.
        // Plugins add registrations during InitAsync, router consumes them at runtime.
        services.TryAddSingleton<MessageHandlerRegistry>();
        services.TryAddSingleton<IHandlerRegistrator>(sp => sp.GetRequiredService<MessageHandlerRegistry>());

        services.AddSingleton<MessageRouter>();
        services.AddSingleton<IMessageRouter>(sp => sp.GetRequiredService<MessageRouter>());
    }
}

