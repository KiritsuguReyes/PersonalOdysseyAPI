using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Controllers.Reservas.Models;

public class CrearReservaModel
{
    /// <summary>Token devuelto por POST api/cotizaciones.</summary>
    [Required]
    public string TokenCotizacion { get; set; } = string.Empty;

    /// <summary>Token devuelto por GET api/configuracion/publica junto con los términos mostrados.</summary>
    [Required]
    public string TokenTerminos { get; set; } = string.Empty;

    public bool AceptoTerminos { get; set; }

    /// <summary>Referencia única por cliente para que un reintento devuelva la misma reserva.</summary>
    [Required, StringLength(64, MinimumLength = 8)]
    [RegularExpression(@"^[A-Za-z0-9\-_]+$", ErrorMessage = "Solo letras, números, guion y guion bajo")]
    public string ReferenciaSolicitud { get; set; } = string.Empty;

    public RespaldoFiscalModel? RespaldoFiscal { get; set; }
}

/// <summary>
/// Números de respaldo de una exoneración. El personal los valida antes del cobro.
/// </summary>
public class RespaldoFiscalModel
{
    [StringLength(60)]
    public string? NumeroOrdenCompraExenta { get; set; }

    [StringLength(60)]
    public string? NumeroResolucionExoneracion { get; set; }

    [StringLength(500)]
    public string? Nota { get; set; }
}

public class FiltroMisReservasModel : ConsultaPaginadaModel
{
    /// <summary>Código del estado: pendiente, confirmada, rechazada, vencida, cancelada o completada.</summary>
    public string? Estado { get; set; }

    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class ReservaResumenModel
{
    public int ReservaId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public string Modalidad { get; set; } = string.Empty;
    public string? Paquete { get; set; }
    public string Destino { get; set; } = string.Empty;
    public string Hotel { get; set; } = string.Empty;
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Viajeros { get; set; }
    public decimal PrecioFinalPersona { get; set; }
    public decimal TotalAPagar { get; set; }
    public DateTime VenceEn { get; set; }
    public DateTime FechaSolicitud { get; set; }
}

public class ReservaDetalleModel
{
    public int ReservaId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public string Modalidad { get; set; } = string.Empty;
    public int? SalidaPaqueteId { get; set; }
    public string? Paquete { get; set; }
    public string Destino { get; set; } = string.Empty;
    public int HotelId { get; set; }
    public string Hotel { get; set; } = string.Empty;
    public int PlanHotelId { get; set; }
    public string Plan { get; set; } = string.Empty;
    public string Alimentacion { get; set; } = string.Empty;
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Noches { get; set; }
    public TramoReservaModel Ida { get; set; } = new();
    public TramoReservaModel Vuelta { get; set; } = new();
    public int Viajeros { get; set; }
    public int Habitaciones { get; set; }
    public decimal PrecioBrutoPersona { get; set; }
    public string? Oferta { get; set; }
    public decimal DescuentoPersona { get; set; }
    public decimal PrecioFinalPersona { get; set; }
    public ImportesReservaModel Importes { get; set; } = new();
    public List<ImpuestoReservaModel> Impuestos { get; set; } = [];
    public string Moneda { get; set; } = MonedasCodigo.Lempira;
    public DateTime VenceEn { get; set; }
    public bool HotelConfirmado { get; set; }
    public bool TransporteConfirmado { get; set; }
    public DateTime? DecididaEn { get; set; }
    public DateTime FechaSolicitud { get; set; }
}

public class TramoReservaModel
{
    public int SalidaId { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime SaleEn { get; set; }
    public DateTime LlegaEn { get; set; }
    public string Estado { get; set; } = string.Empty;
}

/// <summary>
/// Desglose de personal_odyssey_reservas.resumen_importes_reserva.
/// </summary>
public class ImportesReservaModel
{
    public decimal Subtotal { get; set; }
    public decimal TotalImpuestos { get; set; }
    public decimal ImpuestosPorSumar { get; set; }
    public decimal TotalExonerado { get; set; }
    public decimal TotalAPagar { get; set; }
}

public class ImpuestoReservaModel
{
    public int ImpuestoReservaId { get; set; }
    public string Impuesto { get; set; } = string.Empty;
    public string Concepto { get; set; } = string.Empty;
    public decimal BaseImponible { get; set; }
    public decimal TasaPorcentaje { get; set; }
    public decimal Importe { get; set; }
    public decimal ImporteExonerado { get; set; }
    public bool IncluidoEnSubtotal { get; set; }
}

public class EventoPublicoModel
{
    public int EventoId { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string TipoNombre { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string? Motivo { get; set; }

    /// <summary>Presente cuando el evento es una alternativa propuesta por el agente.</summary>
    public PropuestaPublicaModel? Propuesta { get; set; }
}

public class PropuestaPublicaModel
{
    public string Estado { get; set; } = string.Empty;
    public DateTime VenceEn { get; set; }
    public CotizacionModel Itinerario { get; set; } = new();
    public decimal ImporteAnterior { get; set; }
    public decimal ImporteNuevo { get; set; }
    public decimal Diferencia { get; set; }
}

public class PagoReservaModel
{
    public int PagoId { get; set; }
    public decimal Monto { get; set; }
    public decimal MontoReembolsado { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public string? Referencia { get; set; }
    public DateTime Fecha { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public class CancelarReservaModel
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Motivo { get; set; } = string.Empty;
}

public class ResponderAlternativaModel
{
    [Required]
    public bool? Aceptada { get; set; }

    [StringLength(500)]
    public string? Motivo { get; set; }
}

/// <summary>
/// Estado de la reserva tras una transición y el efecto sobre el pago simulado.
/// </summary>
public class ReservaEstadoModel
{
    public int ReservaId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public decimal TotalAPagar { get; set; }
    public string? ResultadoPago { get; set; }
    public decimal MontoReembolsado { get; set; }
}

public class RespuestaAlternativaModel
{
    public bool Aceptada { get; set; }
    public ReservaDetalleModel Reserva { get; set; } = new();
    public string? ResultadoPago { get; set; }
    public decimal Diferencia { get; set; }
}
