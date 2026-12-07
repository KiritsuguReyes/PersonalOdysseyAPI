using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace PersonalOdysseyAPI.Security.Environments;

/// <summary>
/// Configuración JWT. Se carga una sola vez al arrancar desde la sección "Jwt" de appsettings.
/// </summary>
public static class AuthConfigEnv
{
    public const int DuracionAccessTokenDias = 10;
    public const int DuracionRefreshTokenDias = 45;

    public static string SecretKey { get; private set; } = string.Empty;
    public static string Issuer { get; private set; } = string.Empty;
    public static string Audience { get; private set; } = string.Empty;

    public static void Cargar(IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt");

        SecretKey = jwt["SecretKey"] ?? string.Empty;
        Issuer = jwt["Issuer"] ?? string.Empty;
        Audience = jwt["Audience"] ?? string.Empty;

        // HmacSha256 exige una llave de al menos 256 bits
        if (Encoding.UTF8.GetByteCount(SecretKey) < 32)
            throw new InvalidOperationException("Jwt:SecretKey debe tener al menos 32 caracteres.");

        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("Jwt:Issuer y Jwt:Audience son requeridos.");
    }

    public static TokenValidationParameters CrearParametrosValidacion()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey)),
            ClockSkew = TimeSpan.Zero
        };
    }
}
