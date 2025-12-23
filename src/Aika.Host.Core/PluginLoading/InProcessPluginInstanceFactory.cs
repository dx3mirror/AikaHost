using Aika.Host.Core.Abstractions.PluginLoading;
using Aika.Host.Core.Models.PluginLoading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading;

internal class InProcessPluginInstanceFactory(ILogger<InProcessPluginInstanceFactory> logger) : IPluginInstanceFactory
{
    private readonly ILogger<InProcessPluginInstanceFactory> _logger = logger;

    public Task<IPlugin> CreateInstanceAsync(LoadedPluginInfo pluginInfo, IServiceProvider bootstrapServices, CancellationToken cancellationToken)
    {
        var pluginType = pluginInfo.PluginClrType;
        try
        {
            // Plugins may rely on DI in constructors (common pattern). We use ActivatorUtilities so both
            // parameterless and DI constructors work.
            var createdInstance = ActivatorUtilities.CreateInstance(bootstrapServices, pluginType);
            if (createdInstance is IPlugin instance)
            {
                return Task.FromResult(instance);
            }

            throw new InvalidOperationException($"Failed to cast created instance to IPlugin for type {pluginType.FullName}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create instance of {PluginType}. Ensure all constructor parameters can be resolved from DI container.", pluginType.FullName);
            throw;
        }
    }
}
