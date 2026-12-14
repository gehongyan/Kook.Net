using Kook.Net.Converters;
using System.Text.Json.Serialization;

namespace Kook.API;

internal class VoiceModule : ModuleBase
{
    [JsonPropertyName("src")]
    public required string Source { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("media_id")]
    public ulong? MediaId { get; set; }

    [JsonPropertyName("duration")]
    public double? Duration { get; set; }

    [JsonPropertyName("is_chat_voice")]
    [JsonConverter(typeof(NumberBooleanConverter))]
    public bool IsChatVoice { get; set; }

    [JsonPropertyName("size")]
    public int? Size { get; set; }

    [JsonPropertyName("external")]
    public bool? External { get; set; }

    [JsonPropertyName("canDownload")]
    public bool? CanDownload { get; set; }
}
