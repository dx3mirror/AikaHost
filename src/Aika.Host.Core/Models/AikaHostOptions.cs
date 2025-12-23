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
    public int MessageBufferSize { get; set; } = 100_000;
    public int MessageWorkersCount { get; set; } = Environment.ProcessorCount;
}
