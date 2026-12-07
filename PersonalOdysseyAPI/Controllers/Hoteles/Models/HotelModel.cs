using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Hoteles.Models;

public class HotelResumenModel
{
    public int HotelId { get; set; }
    public int DestinoId { get; set; }
    public string DestinoNombre { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public int PlanesActivos { get; set; }
}

public class HotelModel
{
    public int HotelId { get; set; }
    public int DestinoId { get; set; }
    public string DestinoNombre { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? Contacto { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}

public class ListarHotelesModel : ConsultaPaginadaModel
{
    public int? DestinoId { get; set; }
    public bool? Activo { get; set; }
    public string? Q { get; set; }
}

public class CrearHotelModel
{
    [Range(1, int.MaxValue)]
    public int DestinoId { get; set; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Direccion { get; set; }

    [StringLength(300)]
    public string? Contacto { get; set; }
}

public class ActualizarHotelModel
{
    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    [StringLength(300)]
    public string? Direccion { get; set; }

    [StringLength(300)]
    public string? Contacto { get; set; }

    public bool? Activo { get; set; }
}
