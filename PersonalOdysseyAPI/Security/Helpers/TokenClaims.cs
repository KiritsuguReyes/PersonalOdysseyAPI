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

        // Solo el perfil que corresponde al tipo de cuenta; un perfil eliminado no genera claims
        var cliente = usuario.ClienteUsuario;
        if (usuario.TipoUsuario.Codigo == CodigosCuenta.TipoCliente && cliente is { Eliminado: false })
        {
            claims.Add(new Claim(AuthClaimTypes.ClienteId, cliente.Id.ToString()));
            claims.Add(new Claim(AuthClaimTypes.Nombre, cliente.Nombre));
        }

        var empleado = usuario.EmpleadoUsuario;
        if (usuario.TipoUsuario.Codigo == CodigosCuenta.TipoEmpleado && empleado is { Eliminado: false })
        {
            claims.Add(new Claim(AuthClaimTypes.EmpleadoId, empleado.Id.ToString()));
            claims.Add(new Claim(AuthClaimTypes.Nombre, empleado.Nombre));
            claims.Add(new Claim(AuthClaimTypes.Rol, empleado.Rol.Codigo));
        }

        return claims;
    }
}
