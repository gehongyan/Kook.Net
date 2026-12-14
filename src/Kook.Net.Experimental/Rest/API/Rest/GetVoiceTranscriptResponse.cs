using Kook.Rest;
using System.Text.Json.Serialization;

namespace Kook.API.Rest;

internal class GetVoiceTranscriptResponse
{
    [JsonPropertyName("status")]
    public required VoiceTranscriptStatus Status { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }
}
