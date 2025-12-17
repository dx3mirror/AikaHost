using Aika.Host.Core.Exceptions;
using Aika.Host.Core.Extensions;

namespace Aika.Host.Extensions;

public static class DependencyInjectionExtensions
{
    public static async Task LoadPluginsAsync(this IServiceCollection services, IConfiguration configuration)
    {
        try
        {
            var cts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromMinutes(5));
            await services.AddAikaPluginsAsync(configuration, cts.Token);
        }
        catch (PluginLoadFailedException ex)
        {
            Console.WriteLine(
                string.IsNullOrWhiteSpace(ex.Message) 
                ? "Fail to load plugin"
                : ex.Message
            );
            Exit();
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("Plugins loading timeout");
            Exit();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString()); 
            Exit();
        }
    }

    private static void Exit()
    {
        Console.WriteLine("Press any key to close app...");
        Console.ReadKey();
        Environment.Exit(-1);
    }
}
