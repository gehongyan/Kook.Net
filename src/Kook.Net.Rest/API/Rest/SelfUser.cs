using System.Text.Json.Serialization;

namespace Kook.API.Rest;

internal class SelfUser : User
{
    [JsonPropertyName("mobile_verified")]
    public bool MobileVerified { get; set; }

    [JsonPropertyName("mobile_prefix")]
    public string? MobilePrefix { get; set; }

    [JsonPropertyName("mobile")]
    public string? Mobile { get; set; }

    [JsonPropertyName("invited_count")]
    public int InvitedCount { get; set; }
}
