using System.Security.Claims;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Security.Models;

namespace PersonalOdysseyAPI.Security.Helpers;

public class TokenClaims
{
    public const string TipoAcceso = "access";
    public const string TipoRefresh = "refresh";

    public JwtModel AddClaims(List<Claim> claims, int durationDays, string tipoToken)
    {
        // Copia para que el access y el refresh token no compartan la misma lista
        var claimsToken = new List<Claim>(claims)
        {
            new(AuthClaimTypes.LoggedOn, DateTime.Now.ToString("O")),
            new(AuthClaimTypes.TipoToken, tipoToken)
        };

        return new JwtModel
        {
            ExpireTime = TimeSpan.FromDays(durationDays),
            Claims = claimsToken.ToArray()
        };
    }

    public List<Claim> CreateClaims(Usuario usuario, string sesionType, string sesionId)
    {
        var claims = new List<Claim>
        {
            new(AuthClaimTypes.UsuarioId, usuario.Id.ToString()),
            new(AuthClaimTypes.Correo, usuario.Correo),
            new(AuthClaimTypes.TipoUsuario, usuario.TipoUsuario.Codigo),
            new(AuthClaimTypes.IdSesion, sesionId),
            new(AuthClaimTypes.SessionType, sesionType)
        };

        if (usuario.ClienteUsuario != null)
        {
            claims.Add(new Claim(AuthClaimTypes.ClienteId, usuario.ClienteUsuario.Id.ToString()));
            claims.Add(new Claim(AuthClaimTypes.Nombre, usuario.ClienteUsuario.Nombre));
        }

        if (usuario.EmpleadoUsuario != null)
        {
            claims.Add(new Claim(AuthClaimTypes.EmpleadoId, usuario.EmpleadoUsuario.Id.ToString()));
            claims.Add(new Claim(AuthClaimTypes.Nombre, usuario.EmpleadoUsuario.Nombre));
            claims.Add(new Claim(AuthClaimTypes.Rol, usuario.EmpleadoUsuario.Rol.Codigo));
        }

        return claims;
    }
}
