using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.Disponibilidad.Models;

/// <summary>
/// Contrato común de selección de viaje para cotizar, reservar y proponer alternativas.
/// Predeterminada: SalidaPaqueteId. Modificada: SalidaPaqueteId y OpcionIds.
/// Desde cero: HotelId, PlanHotelId, Entrada, Salida, TransporteIdaId y TransporteVueltaId.
/// </summary>
public class SeleccionViajeModel
{
    /// <summary>predeterminada, modificada o desde_cero.</summary>
    [Required]
    public string Modalidad { get; set; } = string.Empty;

    public int? SalidaPaqueteId { get; set; }

    /// <summary>Opciones de la salida (una por tipo) para la modalidad modificada.</summary>
    public List<int>? OpcionIds { get; set; }

    public int? HotelId { get; set; }
    public int? PlanHotelId { get; set; }

    /// <summary>Fecha de entrada al hotel (hora local de Honduras).</summary>
    public DateTime? Entrada { get; set; }

    /// <summary>Fecha de salida del hotel (hora local de Honduras).</summary>
    public DateTime? Salida { get; set; }

    public int? TransporteIdaId { get; set; }
    public int? TransporteVueltaId { get; set; }

    [Range(1, 50)]
    public int Viajeros { get; set; }

    [Range(1, 25)]
    public int Habitaciones { get; set; }
}

public class CotizarViajeModel : SeleccionViajeModel
{
    /// <summary>Registro Tributario Nacional opcional del comprador (14 dígitos).</summary>
    [RegularExpression(@"^\d{14}$", ErrorMessage = "El RTN debe tener 14 dígitos")]
    public string? RtnComprador { get; set; }
}
