using System.Security.Claims;
using PersonalOdysseyAPI.Security.Models;

namespace PersonalOdysseyAPI.Security.Helpers;

/// <summary>
/// Lectura de los IDs del token. Las policies garantizan que el claim exista en las acciones que lo usan.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static int UsuarioId(this ClaimsPrincipal user) =>
        Convert.ToInt32(user.FindFirstValue(AuthClaimTypes.UsuarioId));

    public static int ClienteId(this ClaimsPrincipal user) =>
        Convert.ToInt32(user.FindFirstValue(AuthClaimTypes.ClienteId));

    public static int? EmpleadoId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AuthClaimTypes.EmpleadoId), out var id) ? id : null;
}
