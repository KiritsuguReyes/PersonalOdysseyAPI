using System.Text.Json.Serialization;

namespace PersonalOdysseyAPI.Security.DTO;

public class AuthClaimsListDto
{
    [JsonPropertyName("claims")]
    public List<AuthClaimDetailListDto> Claims { get; set; } = [];

    /// <summary>Vencimiento del access token en segundos Unix.</summary>
    [JsonPropertyName("expirate")]
    public long Expirate { get; set; }
}

public class AuthClaimDetailListDto
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}
