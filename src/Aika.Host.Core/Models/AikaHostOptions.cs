using Aika.Helpers;
using NuGet.Versioning;
using System.Text.Json.Serialization;

namespace Aika.Host.Core.Models;

internal class AikaHostOptions
{
    public const string SectionKey = "AikaHost";

    [JsonConverter(typeof(NuGetVersionJsonConverter))]
    public NuGetVersion CurrentHostVersion { get; set; } = NuGetVersion.Parse("1.0.0");
    public string PluginFolder { get; set; } = "plugins";

    /// <summary>
    /// When true, the host terminates on any plugin load error. When false, the host continues startup
    /// and only successfully loaded plugins will be initialized and started.
    /// </summary>
    public bool FailFastOnPluginLoadErrors { get; set; } = true;

    public int MessageBufferSize { get; set; } = 100_000;
    public int MessageWorkersCount { get; set; } = Environment.ProcessorCount;
}
