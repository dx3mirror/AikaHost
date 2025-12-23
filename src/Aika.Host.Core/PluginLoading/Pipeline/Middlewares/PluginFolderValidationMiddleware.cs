using Aika.Host.Core.Exceptions;
using Microsoft.Extensions.Logging;

namespace Aika.Host.Core.PluginLoading.Pipeline.Middlewares;

/// <summary>
/// Resolves and validates plugin folder location.
/// Handles common dev/prod hosting scenarios (dotnet run vs running from bin output).
/// </summary>
internal sealed class PluginFolderValidationMiddleware(ILogger<PluginFolderValidationMiddleware> logger) : IPluginLoadingMiddleware
{
    private readonly ILogger<PluginFolderValidationMiddleware> _logger = logger;

    public string StageName => "ValidatePluginFolder";

    public Task InvokeAsync(PluginLoadingContext context, PluginLoadingDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        context.CancellationToken.ThrowIfCancellationRequested();

        var configured = context.Options.PluginFolder;
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException("PluginFolder is not configured.");
        }

        var pluginFolder = ResolvePluginFolder(configured);
        context.PluginFolder = pluginFolder;

        _logger.LogInformation("Using plugin folder: {PluginFolder}", pluginFolder);

        if (!Directory.Exists(pluginFolder))
        {
            throw new PluginLoadFailedException($"Plugin directory does not exist: '{pluginFolder}'");
        }

        return next(context);
    }

    private static string ResolvePluginFolder(string configured)
    {
        if (Path.IsPathRooted(configured))
        {
            return Path.GetFullPath(configured);
        }

        // Prefer current working directory (dotnet run обычно ставит её в папку проекта),
        // но также поддержим запуск из bin/Debug/... (fallback: AppContext.BaseDirectory)
        // и "подъём вверх" по папкам для dev-сценариев.
        var currentDir = Directory.GetCurrentDirectory();
        var baseDir = AppContext.BaseDirectory;

        var candidates = new List<string>
        {
            Path.GetFullPath(configured, currentDir),
            Path.GetFullPath(configured, baseDir)
        };

        var parent = new DirectoryInfo(currentDir);
        for (var i = 0; i < 6 && parent.Parent is not null; i++)
        {
            parent = parent.Parent;
            candidates.Add(Path.GetFullPath(configured, parent.FullName));
        }

        // Лучший кандидат: существует и содержит хотя бы один plugin.json
        foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(candidate))
            {
                continue;
            }

            if (LooksLikeValidPluginsFolder(candidate))
            {
                return candidate;
            }
        }

        // Если plugin.json не нашли, но директория есть — вернём первый существующий путь.
        foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        // Иначе вернём самый предсказуемый.
        return Path.GetFullPath(configured, currentDir);
    }

    private static bool LooksLikeValidPluginsFolder(string pluginFolder)
    {
        if (!Directory.Exists(pluginFolder))
        {
            return false;
        }

        var manifests = Directory.EnumerateFiles(pluginFolder, "plugin.json", SearchOption.AllDirectories);

        foreach (var manifestPath in manifests)
        {
            var manifestDir = Path.GetDirectoryName(manifestPath);
            if (string.IsNullOrWhiteSpace(manifestDir))
            {
                continue;
            }

            // We treat a folder as valid only if at least one plugin directory contains dlls.
            if (Directory.EnumerateFiles(manifestDir, "*.dll", SearchOption.TopDirectoryOnly).Any())
            {
                return true;
            }
        }

        // Found manifests but no plugin dlls near them => likely an incomplete copy in bin output.
        return false;
    }
}


