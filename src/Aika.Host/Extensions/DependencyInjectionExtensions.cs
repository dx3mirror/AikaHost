using Aika.Host.BusMiddlewares;
using Aika.Host.Core.Exceptions;
using Aika.Host.Core.Extensions;
using Aika.Host.Helpers;
using Serilog;

namespace Aika.Host.Extensions;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddBusPipline(this IServiceCollection services)
    {
        return services.AddAikaBusPipline(pipline =>
        {
            if (EnvHelper.IsDevelopment())
            {
                pipline.AddPipe<MetricsMiddleware>()
                    .AddPipe<MessageDebugMiddleware>();
            }
        });
    }

    public static IServiceCollection AddLogging(this IServiceCollection services, IConfiguration configuration)
    {
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .CreateLogger();

        services.AddSerilog(Log.Logger);
        return services;
    }

    public static async Task LoadPluginsAsync(this IServiceCollection services, IConfiguration configuration)
    {
        try
        {
            var cts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromMinutes(10));
            await services.AddAikaPluginsAsync(configuration, cts.Token);
        }
        catch (PluginLoadFailedException ex)
        {
            var msg = string.IsNullOrWhiteSpace(ex.Message)
                ? "Fail to load plugin"
                : ex.Message;
            Log.Error(msg);
            Exit();
        }
        catch (TaskCanceledException)
        {
            Log.Error("Plugins loading timeout");
            Exit();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Something go wrong..."); 
            Exit();
        }
    }

    private static void Exit()
    {
        Log.Information("exiting...");

        if (EnvHelper.IsDevelopment())
        {
            Log.Information("Press any key to close app...");
            Console.ReadKey();
        }

        Environment.Exit(-1);
    }
}
