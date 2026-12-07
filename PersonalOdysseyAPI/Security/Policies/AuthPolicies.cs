using Microsoft.AspNetCore.Authorization;
using PersonalOdysseyAPI.Security.Models;

namespace PersonalOdysseyAPI.Security.Policies;

/// <summary>
/// Uso: [Authorize(Policy = AuthPolicies.Cliente)]. Para "cualquier sesión" basta [Authorize].
/// </summary>
public static class AuthPolicies
{
    public const string Cliente = "Cliente";
    public const string Personal = "Personal";
    public const string Admin = "Admin";

    public static void Configurar(AuthorizationOptions options)
    {
        options.AddPolicy(Cliente, policy =>
            policy.RequireClaim(AuthClaimTypes.TipoUsuario, CodigosCuenta.TipoCliente));

        options.AddPolicy(Personal, policy =>
            policy.RequireClaim(AuthClaimTypes.Rol, CodigosCuenta.RolAgenteReservas, CodigosCuenta.RolAdministrador));

        options.AddPolicy(Admin, policy =>
            policy.RequireClaim(AuthClaimTypes.Rol, CodigosCuenta.RolAdministrador));
    }
}
