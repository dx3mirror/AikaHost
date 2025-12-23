using Aika.Host.Core.PluginLoading.Reflection;

namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Configures shared contracts load context (used to keep contract type identity across plugins).
/// </summary>
internal sealed class SharedContractsSetupMiddleware : IPluginLoadingMiddleware
{
    public string StageName => "SharedContractsSetup";

    public Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(context.PluginFolder))
        {
            throw new InvalidOperationException("PluginFolder has not been set by previous middleware.");
        }

        SharedContractsLoadContext.Instance.SetPluginsRootPath(context.PluginFolder);
        return next(context);
    }
}


