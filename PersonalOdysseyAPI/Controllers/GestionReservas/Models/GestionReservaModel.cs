using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using PersonalOdysseyAPI.Controllers.Disponibilidad.Models;
using PersonalOdysseyAPI.Controllers.Reservas.Models;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.GestionReservas.Models;

public class FiltroGestionReservasModel : ConsultaPaginadaModel
{
    /// <summary>Código del estado: pendiente, confirmada, rechazada, vencida, cancelada o completada.</summary>
    public string? Estado { get; set; }

    public int? ClienteId { get; set; }

    /// <summary>Filtra por fecha de entrada desde.</summary>
    public DateTime? Desde { get; set; }

    /// <summary>Filtra por fecha de entrada hasta.</summary>
    public DateTime? Hasta { get; set; }

    /// <summary>Solicitudes cuyo plazo de decisión vence antes de esta fecha.</summary>
    public DateTime? VenceAntesDe { get; set; }
}

public class ReservaBandejaModel
{
    public int ReservaId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public string Modalidad { get; set; } = string.Empty;
    public int ClienteId { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public string? Paquete { get; set; }
    public string Destino { get; set; } = string.Empty;
    public string Hotel { get; set; } = string.Empty;
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Viajeros { get; set; }
    public decimal TotalAPagar { get; set; }
    public DateTime VenceEn { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public bool HotelConfirmado { get; set; }
    public bool TransporteConfirmado { get; set; }
    public bool PlazoVencido { get; set; }
    public bool TransporteAfectado { get; set; }
    public bool TieneRtn { get; set; }
}

public class ReservaGestionModel
{
    public ReservaDetalleModel Reserva { get; set; } = new();
    public ClienteReservaModel Cliente { get; set; } = new();
    public string? RtnComprador { get; set; }
    public JsonElement? RespaldoFiscal { get; set; }
    public DateTime? HotelConfirmadoEn { get; set; }
    public DateTime? TransporteConfirmadoEn { get; set; }
    public string? Agente { get; set; }
    public ResumenPagoModel Pago { get; set; } = new();
}

public class ClienteReservaModel
{
    public int ClienteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string Categoria { get; set; } = string.Empty;
}

public class ResumenPagoModel
{
    public decimal Autorizado { get; set; }
    public decimal Cobrado { get; set; }
    public decimal Reembolsado { get; set; }
    public string? UltimoEstado { get; set; }
    public bool AutorizacionVigente { get; set; }
}

public class EventoGestionModel
{
    public int EventoId { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string TipoNombre { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public int? AutorUsuarioId { get; set; }
    public string? Responsable { get; set; }
    public string? Motivo { get; set; }
    public string? AccionTomada { get; set; }
    public JsonElement? Detalle { get; set; }
}

public class RegistrarConfirmacionesModel
{
    /// <summary>Fecha y hora en que el hotel confirmó (hora local).</summary>
    public DateTime? FechaHotel { get; set; }

    /// <summary>Fecha y hora en que el transporte confirmó (hora local).</summary>
    public DateTime? FechaTransporte { get; set; }

    [StringLength(500)]
    public string? Nota { get; set; }
}

public class ConfirmacionesModel
{
    public int ReservaId { get; set; }
    public DateTime? HotelConfirmadoEn { get; set; }
    public DateTime? TransporteConfirmadoEn { get; set; }
    public bool ListaParaConfirmar { get; set; }
}

public class ConfirmarReservaModel
{
    [StringLength(500)]
    public string? Observacion { get; set; }
}

public class RechazarReservaModel
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Motivo { get; set; } = string.Empty;
}

public class CancelarReservaGestionModel
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Motivo { get; set; } = string.Empty;

    /// <summary>Devuelve el 100 % del cobro sin importar la anticipación (por ejemplo, causa atribuible a la agencia).</summary>
    public bool ReembolsoTotal { get; set; }
}

public class CompletarReservaModel
{
    [StringLength(500)]
    public string? Nota { get; set; }
}

public class ResolverExoneracionModel
{
    /// <summary>aprobar o rechazar.</summary>
    [Required, RegularExpression("^(aprobar|rechazar)$", ErrorMessage = "La decisión debe ser aprobar o rechazar")]
    public string Decision { get; set; } = string.Empty;

    /// <summary>Importe exonerado por renglón fiscal. Requerido al aprobar.</summary>
    public List<RenglonExoneracionModel>? Renglones { get; set; }

    [StringLength(60)]
    public string? NumeroOrdenCompraExenta { get; set; }

    [StringLength(60)]
    public string? NumeroResolucionExoneracion { get; set; }

    [Required, StringLength(500, MinimumLength = 3)]
    public string Motivo { get; set; } = string.Empty;
}

public class RenglonExoneracionModel
{
    [Required]
    public int ImpuestoReservaId { get; set; }

    [Range(0, 999_999_999)]
    public decimal ImporteExonerado { get; set; }
}

public class ExoneracionResultadoModel
{
    public int ReservaId { get; set; }
    public List<ImpuestoReservaModel> Impuestos { get; set; } = [];
    public ImportesReservaModel Importes { get; set; } = new();
    public int? NuevaAutorizacionId { get; set; }
    public decimal MontoAutorizado { get; set; }
}

public class RegistrarIncidenteModel
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Motivo { get; set; } = string.Empty;

    /// <summary>hotel, transporte_ida, transporte_vuelta u otro.</summary>
    [Required, RegularExpression("^(hotel|transporte_ida|transporte_vuelta|otro)$",
        ErrorMessage = "El servicio debe ser hotel, transporte_ida, transporte_vuelta u otro")]
    public string ServicioAfectado { get; set; } = string.Empty;

    /// <summary>Texto que verá el cliente. Si se omite, el incidente queda interno y no genera aviso.</summary>
    [StringLength(500)]
    public string? DescripcionPublica { get; set; }

    [StringLength(1000)]
    public string? AccionTomada { get; set; }
}

public class ProponerAlternativaModel
{
    [Required]
    public SeleccionViajeModel Seleccion { get; set; } = new();

    [Required, StringLength(500, MinimumLength = 3)]
    public string Motivo { get; set; } = string.Empty;

    /// <summary>Hora local de Honduras hasta la que el cliente puede responder.</summary>
    [Required]
    public DateTime? VenceEn { get; set; }

    [StringLength(500)]
    public string? MensajeCliente { get; set; }
}

public class EventoCreadoModel
{
    public int EventoId { get; set; }
    public int ReservaId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public bool AvisoGenerado { get; set; }
    public PropuestaPublicaModel? Propuesta { get; set; }
}
