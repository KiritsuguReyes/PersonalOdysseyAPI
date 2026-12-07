using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.Paquetes.Opciones.Models;

public class OpcionPaqueteModel
{
    public int OpcionId { get; set; }
    public int SalidaPaqueteId { get; set; }
    public int TipoId { get; set; }
    public string TipoCodigo { get; set; } = string.Empty;
    public string TipoNombre { get; set; } = string.Empty;
    public int? PlanHotelId { get; set; }
    public string? PlanNombre { get; set; }
    public string? HotelNombre { get; set; }
    public int? SalidaTransporteId { get; set; }
    public DateTime? TransporteSaleEn { get; set; }
    public string? TransporteOperador { get; set; }
    public int? NochesAdicionales { get; set; }
    public decimal AjustePersona { get; set; }
    public bool Activa { get; set; }
}

public class CrearOpcionPaqueteModel
{
    /// <summary>Tipo de opción del catálogo tipos_opcion_paquete (plan_hotel, ida, vuelta o noches).</summary>
    [Required]
    public int? TipoId { get; set; }

    /// <summary>Requerido para el tipo plan_hotel.</summary>
    public int? PlanHotelId { get; set; }

    /// <summary>Requerido para los tipos ida y vuelta.</summary>
    public int? SalidaTransporteId { get; set; }

    /// <summary>Requerido para el tipo noches.</summary>
    [Range(1, 30)]
    public int? NochesAdicionales { get; set; }

    /// <summary>Ajuste por viajero en lempiras. Puede ser negativo.</summary>
    [Required, Range(typeof(decimal), "-9999999999", "9999999999")]
    public decimal? AjustePersona { get; set; }
}

public class ActualizarOpcionPaqueteModel
{
    [Range(typeof(decimal), "-9999999999", "9999999999")]
    public decimal? AjustePersona { get; set; }

    public bool? Activa { get; set; }
}
