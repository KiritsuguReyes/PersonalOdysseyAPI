using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Destinos.Models;

public class DestinoModel
{
    public int DestinoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}

public class ListarDestinosModel : ConsultaPaginadaModel
{
    public string? Q { get; set; }
    public bool? Activo { get; set; }
}

public class CrearDestinoModel
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string Departamento { get; set; } = string.Empty;
}

public class ActualizarDestinoModel
{
    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    [StringLength(100, MinimumLength = 2)]
    public string? Departamento { get; set; }

    public bool? Activo { get; set; }
}
