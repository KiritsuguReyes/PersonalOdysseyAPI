using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Security.DTO;

public class RegistroClienteDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254)]
    public string Correo { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
    public string Contrasena { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Telefono { get; set; }
}

public class ActualizarPerfilDto
{
    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    /// <summary>Teléfono de contacto. Enviá una cadena vacía para quitarlo.</summary>
    [StringLength(30)]
    [RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "El teléfono solo admite dígitos, espacios y + - ( )")]
    public string? Telefono { get; set; }
}

public class CambiarContrasenaDto
{
    [Required]
    public string ContrasenaActual { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
    public string ContrasenaNueva { get; set; } = string.Empty;
}

/// <summary>
/// Cuenta y perfil propio, sin datos de credenciales.
/// </summary>
public class PerfilDto
{
    public int UsuarioId { get; set; }
    public string Correo { get; set; } = string.Empty;
    public string TipoUsuario { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public int? ClienteId { get; set; }
    public string? Categoria { get; set; }
    public int? EmpleadoId { get; set; }
    public string? Rol { get; set; }
    public string? RolNombre { get; set; }

    /// <summary>Permisos para que la interfaz arme el menú: cliente, personal, admin.</summary>
    public List<string> Permisos { get; set; } = [];
}
