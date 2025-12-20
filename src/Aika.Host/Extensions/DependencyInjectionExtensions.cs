using Aika.Host.Core.Exceptions;
using Aika.Host.Core.Extensions;
using Serilog;

namespace Aika.Host.Extensions;

public static class DependencyInjectionExtensions
{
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

        if (IsDevelopment())
        {
            Log.Information("Press any key to close app...");
            Console.ReadKey();
        }

        Environment.Exit(-1);
    }

    public static bool IsDevelopment()
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                          ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

        return string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase);
    }
}
