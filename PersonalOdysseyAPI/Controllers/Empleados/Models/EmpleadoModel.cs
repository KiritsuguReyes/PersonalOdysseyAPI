using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Empleados.Models;

public class FiltroEmpleadosModel : ConsultaPaginadaModel
{
    public int? RolId { get; set; }
    public bool? Activo { get; set; }

    /// <summary>Busca por nombre o correo.</summary>
    public string? Q { get; set; }
}

public class EmpleadoAdminModel
{
    public int EmpleadoId { get; set; }
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public int RolId { get; set; }
    public string RolCodigo { get; set; } = string.Empty;
    public string RolNombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class CrearEmpleadoModel
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254)]
    public string Correo { get; set; } = string.Empty;

    /// <summary>Contraseña inicial; el empleado puede cambiarla luego.</summary>
    [Required, StringLength(128, MinimumLength = 8)]
    public string Contrasena { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Telefono { get; set; }

    [Required]
    public int? RolId { get; set; }
}

public class ActualizarEmpleadoModel
{
    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    [StringLength(30)]
    public string? Telefono { get; set; }

    public int? RolId { get; set; }

    /// <summary>Activa o desactiva la cuenta de acceso del empleado.</summary>
    public bool? Activo { get; set; }
}
