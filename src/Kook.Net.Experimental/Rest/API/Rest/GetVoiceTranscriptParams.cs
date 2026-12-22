using System.Text.Json.Serialization;

namespace Kook.API.Rest;

internal class GetVoiceTranscriptParams
{
    [JsonPropertyName("scene")]
    public string Scene => "channel";

    [JsonPropertyName("channel_id")]
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public required ulong ChannelId { get; init; }

    [JsonPropertyName("msg_id")]
    public required Guid MessageId { get; init; }

    [JsonPropertyName("media_id")]
    public required ulong MediaId { get; init; }
}
