using Aika.Host.Core.Models;
using Aika.Host.Core.PluginLoading.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Aika.Host.Core.PluginLoading;

internal sealed class AikaPluginLoader
{
    private readonly IServiceProvider _bootstrapServices;
    private readonly IServiceCollection _serviceDescriptors;

    private readonly AikaHostOptions _options;
    private readonly ILogger<AikaPluginLoader> _logger;
    private readonly PluginLoadingPipeline _pipeline;

    private volatile int _started;

    public AikaPluginLoader(IServiceProvider bootstrapServices, IServiceCollection serviceDescriptors)
    {
        _bootstrapServices = bootstrapServices ?? throw new ArgumentNullException(nameof(bootstrapServices));
        _serviceDescriptors = serviceDescriptors ?? throw new ArgumentNullException(nameof(serviceDescriptors));

        _options = bootstrapServices.GetRequiredService<AikaHostOptions>();
        _pipeline = bootstrapServices.GetRequiredService<PluginLoadingPipeline>();

        var loggerFactory = bootstrapServices.GetRequiredService<ILoggerFactory>();
        _logger = loggerFactory.CreateLogger<AikaPluginLoader>();
    }

    public async Task LoadAikaPluginsAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
        {
            throw new InvalidOperationException("Plugin loading has already started.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(_options.PluginFolder))
        {
            throw new InvalidOperationException("PluginFolder is not configured.");
        }

        _logger.LogInformation("Starting plugin loading from folder: {PluginFolder}", _options.PluginFolder);

        var totalSw = Stopwatch.StartNew();

        var context = new PluginLoadingContext(_bootstrapServices, _serviceDescriptors, _options, cancellationToken);
        await _pipeline.ExecuteAsync(context).ConfigureAwait(false);

        totalSw.Stop();

        var loadedCount = context.LoadingResult?.SuccessfullLoaded.Count ?? 0;
        _logger.LogInformation("Plugin pipeline completed in {Elapsed:F2} ms. Successfully loaded and initialized {SuccessCount} plugins",
            totalSw.Elapsed.TotalMilliseconds,
            loadedCount);
    }
}

