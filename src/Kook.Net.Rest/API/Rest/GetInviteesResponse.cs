using System.Text.Json.Serialization;

namespace Kook.API.Rest;

internal class GetInviteesResponse : PagedResponseBase<Invitee>
{
    [JsonPropertyName("count")]
    public int Count { get; set; }

    [JsonPropertyName("keep_count")]
    public int KeepCount { get; set; }

    [JsonPropertyName("loss_count")]
    public int LossCount { get; set; }
}
