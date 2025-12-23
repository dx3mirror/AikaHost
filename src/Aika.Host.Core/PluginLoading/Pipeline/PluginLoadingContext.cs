using Aika.Host.Core.Models;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.DependencyInjection;

namespace Aika.Host.Core.PluginLoading.Pipeline;

/// <summary>
/// Mutable context shared across plugin-loading pipeline stages.
/// Acts as the "carrier" for all stage inputs/outputs.
/// </summary>
internal sealed class PluginLoadingContext
{
    public PluginLoadingContext(IServiceProvider bootstrapServices, IServiceCollection serviceDescriptors, AikaHostOptions options, CancellationToken cancellationToken)
    {
        BootstrapServices = bootstrapServices ?? throw new ArgumentNullException(nameof(bootstrapServices));
        ServiceDescriptors = serviceDescriptors ?? throw new ArgumentNullException(nameof(serviceDescriptors));
        Options = options ?? throw new ArgumentNullException(nameof(options));
        CancellationToken = cancellationToken;
    }

    /// <summary>
    /// A DI container built from the service collection before plugin services are added.
    /// Used for bootstrapping plugin loading (loaders, orchestrators, etc).
    /// </summary>
    public IServiceProvider BootstrapServices { get; }

    /// <summary>
    /// The main host service collection. Plugins may add services into it during initialization.
    /// </summary>
    public IServiceCollection ServiceDescriptors { get; }

    /// <summary>
    /// Host configuration options for plugin loading.
    /// </summary>
    public AikaHostOptions Options { get; }

    /// <summary>
    /// Cancellation for the whole plugin-loading pipeline.
    /// </summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>
    /// Resolved plugin folder path used by the pipeline. Set by <c>ValidatePluginFolder</c> stage.
    /// </summary>
    public string? PluginFolder { get; set; }

    /// <summary>
    /// Manifests discovered from <see cref="PluginFolder"/>.
    /// </summary>
    public IReadOnlyList<InternalPluginManifest> Manifests { get; set; } = Array.Empty<InternalPluginManifest>();

    /// <summary>
    /// Manifests that passed dependency/compatibility filtering.
    /// </summary>
    public IReadOnlyCollection<InternalPluginManifest> ResolvedManifests { get; set; } = Array.Empty<InternalPluginManifest>();

    /// <summary>
    /// Result of load/create/init stages. Used by failure strategy and registry registration.
    /// </summary>
    public PluginsLoadingResult? LoadingResult { get; set; }
}


