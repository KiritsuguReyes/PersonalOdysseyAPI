using Microsoft.AspNetCore.Mvc;

namespace PersonalOdysseyAPI.Security.DTO;

/// <summary>
/// Cuerpo form-urlencoded de POST /token, con los mismos nombres de campo que YaloCobro.
/// </summary>
public class AuthTokenRequestDto
{
    [FromForm(Name = "grant_type")]
    public string? GrantType { get; set; }

    [FromForm(Name = "username")]
    public string? Username { get; set; }

    [FromForm(Name = "password")]
    public string? Password { get; set; }

    [FromForm(Name = "refresh_token")]
    public string? RefreshToken { get; set; }

    [FromForm(Name = "clientid")]
    public string? ClientId { get; set; }
}
