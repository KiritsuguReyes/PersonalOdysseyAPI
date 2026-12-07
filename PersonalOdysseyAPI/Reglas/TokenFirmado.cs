using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using PersonalOdysseyAPI.Security.Environments;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Tokens cortos firmados con HMAC-SHA256 (cotización y términos). Formato: base64url(json).base64url(firma).
/// La llave se deriva de Jwt:SecretKey con un propósito distinto para que no sirva como JWT.
/// </summary>
public static class TokenFirmado
{
    public static string Firmar<T>(string proposito, T contenido)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(contenido);
        var cuerpo = Base64UrlEncoder.Encode(json);
        var firma = Base64UrlEncoder.Encode(Calcular(proposito, cuerpo));
        return $"{cuerpo}.{firma}";
    }

    /// <summary>
    /// Devuelve el contenido si la firma es válida. La vigencia la revisa quien llama.
    /// </summary>
    public static T? Leer<T>(string proposito, string? token) where T : class
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var partes = token.Trim().Split('.');
        if (partes.Length != 2)
            return null;

        try
        {
            var esperada = Calcular(proposito, partes[0]);
            var recibida = Base64UrlEncoder.DecodeBytes(partes[1]);
            if (!CryptographicOperations.FixedTimeEquals(esperada, recibida))
                return null;

            return JsonSerializer.Deserialize<T>(Base64UrlEncoder.DecodeBytes(partes[0]));
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// Hash estable (hex) de un objeto serializado. Se usa para ligar tokens y reenvíos a una selección.
    /// </summary>
    public static string Hash<T>(T contenido)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(contenido);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public static string HashTexto(string texto) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));

    private static byte[] Calcular(string proposito, string cuerpo)
    {
        var llave = HMACSHA256.HashData(Encoding.UTF8.GetBytes(AuthConfigEnv.SecretKey), Encoding.UTF8.GetBytes("po:" + proposito));
        return HMACSHA256.HashData(llave, Encoding.UTF8.GetBytes(cuerpo));
    }
}
