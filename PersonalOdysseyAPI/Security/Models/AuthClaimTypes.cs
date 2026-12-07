namespace PersonalOdysseyAPI.Security.Models;

/// <summary>
/// Nombres de los claims del token. En los controladores se leen con
/// User.FindFirstValue(AuthClaimTypes.UsuarioId).
/// </summary>
public static class AuthClaimTypes
{
    public const string UsuarioId = "UsuarioId";
    public const string Correo = "Correo";
    public const string Nombre = "Nombre";
    public const string TipoUsuario = "TipoUsuario";
    public const string ClienteId = "ClienteId";
    public const string EmpleadoId = "EmpleadoId";
    public const string Rol = "Rol";
    public const string IdSesion = "IdSesion";
    public const string SessionType = "SessionType";
    public const string LoggedOn = "LoggedOn";
    public const string TipoToken = "TipoToken";
}

/// <summary>
/// Códigos de personal_odyssey_cuentas.tipos_usuario y personal_odyssey_cuentas.roles.
/// </summary>
public static class CodigosCuenta
{
    public const string TipoCliente = "cliente";
    public const string TipoEmpleado = "empleado";

    public const string RolAgenteReservas = "agente_reservas";
    public const string RolAdministrador = "administrador";
}
