using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.Hoteles.Planes.Models;

public class PlanHotelModel
{
    public int PlanId { get; set; }
    public int HotelId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int TipoAlimentacionId { get; set; }
    public string TipoAlimentacionCodigo { get; set; } = string.Empty;
    public string TipoAlimentacion { get; set; } = string.Empty;
    public decimal TarifaNoche { get; set; }
    public DateTime VigenteDesde { get; set; }
    public DateTime? VigenteHasta { get; set; }
    public bool Activo { get; set; }
}

public class ListarPlanesHotelModel
{
    public bool? Activo { get; set; }
}

public class CrearPlanHotelModel
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int TipoAlimentacionId { get; set; }

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    /// <summary>Tarifa en lempiras por habitación y noche.</summary>
    public decimal TarifaNoche { get; set; }

    /// <summary>Inicio de vigencia (se guarda a las 00:00).</summary>
    [Required]
    public DateTime? Desde { get; set; }

    /// <summary>Fin de vigencia opcional (se guarda a las 00:00).</summary>
    public DateTime? Hasta { get; set; }
}

public class ActualizarPlanHotelModel
{
    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    [Range(1, int.MaxValue)]
    public int? TipoAlimentacionId { get; set; }

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    public decimal? TarifaNoche { get; set; }

    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }

    /// <summary>True para quitar la fecha de fin de vigencia.</summary>
    public bool? SinFechaFin { get; set; }

    public bool? Activo { get; set; }
}
