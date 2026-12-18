using System.Text.Json.Serialization;
using Kook.Net.Converters;

namespace Kook.API.Rest;

internal class Invitee
{
    [JsonPropertyName("show_name")]
    public required string ShowName { get; set; }

    [JsonPropertyName("status")]
    public InviteeStatus Status { get; set; }

    [JsonPropertyName("joined_time")]
    [JsonConverter(typeof(DateTimeOffsetUnixTimeMillisecondsConverter))]
    public DateTimeOffset JoinedAt { get; set; }

    [JsonPropertyName("active_time")]
    [JsonConverter(typeof(NullableDateTimeOffsetUnixTimeMillisecondsConverter))]
    public DateTimeOffset? ActiveAt { get; set; }
}
