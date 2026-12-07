using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Transporte.Salidas.Models;

public class SalidaTransporteModel
{
    public int SalidaId { get; set; }
    public int ServicioId { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public string Medio { get; set; } = string.Empty;
    public DateTime SaleEn { get; set; }
    public DateTime LlegaEn { get; set; }
    public decimal TarifaPersona { get; set; }
    public int CupoAgencia { get; set; }
    public int AsientosOcupados { get; set; }
    public int AsientosRestantes { get; set; }
    public int EstadoId { get; set; }
    public string EstadoCodigo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
}

public class ListarSalidasTransporteModel : ConsultaPaginadaModel
{
    public int? ServicioId { get; set; }

    /// <summary>Primer día de partida incluido.</summary>
    public DateTime? Desde { get; set; }

    /// <summary>Último día de partida incluido.</summary>
    public DateTime? Hasta { get; set; }

    /// <summary>Código de estado: programada, suspendida, cancelada o realizada.</summary>
    public string? Estado { get; set; }
}

public class CrearSalidaTransporteModel
{
    [Range(1, int.MaxValue)]
    public int ServicioId { get; set; }

    /// <summary>Partida en hora local de Honduras.</summary>
    [Required]
    public DateTime? SaleEn { get; set; }

    /// <summary>Llegada en hora local de Honduras.</summary>
    [Required]
    public DateTime? LlegaEn { get; set; }

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal TarifaPersona { get; set; }

    [Range(1, 10000)]
    public int CupoAgencia { get; set; }
}

public class ActualizarSalidaTransporteModel
{
    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal? TarifaPersona { get; set; }

    [Range(1, 10000)]
    public int? CupoAgencia { get; set; }

    public DateTime? SaleEn { get; set; }

    public DateTime? LlegaEn { get; set; }
}

public class CambiarEstadoSalidaModel
{
    /// <summary>ID del estado destino (catálogo estados-salida-transporte).</summary>
    [Range(1, int.MaxValue)]
    public int EstadoId { get; set; }

    /// <summary>Obligatorio al suspender o cancelar.</summary>
    [StringLength(500)]
    public string? Motivo { get; set; }
}

public class CambioEstadoSalidaModel
{
    public int SalidaId { get; set; }
    public string EstadoAnteriorCodigo { get; set; } = string.Empty;
    public int EstadoId { get; set; }
    public string EstadoCodigo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int ReservasNotificadas { get; set; }
    public ImpactoTransporteModel Impacto { get; set; } = new();
}

public class ImpactoTransporteModel
{
    public SalidaTransporteModel Salida { get; set; } = new();
    public List<SalidaPaqueteAfectadaModel> SalidasPaquete { get; set; } = [];
    public List<OpcionAfectadaModel> Opciones { get; set; } = [];
    public List<GrupoReservasAfectadasModel> Reservas { get; set; } = [];
    public int TotalReservas { get; set; }
    public int TotalViajeros { get; set; }
}

public class SalidaPaqueteAfectadaModel
{
    public int SalidaPaqueteId { get; set; }
    public int PaqueteId { get; set; }
    public string PaqueteNombre { get; set; } = string.Empty;
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public bool Publicada { get; set; }

    /// <summary>ida o vuelta.</summary>
    public string Uso { get; set; } = string.Empty;
}

public class OpcionAfectadaModel
{
    public int OpcionId { get; set; }
    public int SalidaPaqueteId { get; set; }
    public string PaqueteNombre { get; set; } = string.Empty;
    public string TipoCodigo { get; set; } = string.Empty;
    public bool Activa { get; set; }
}

public class GrupoReservasAfectadasModel
{
    public string EstadoCodigo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public int Viajeros { get; set; }
    public List<ReservaAfectadaModel> Items { get; set; } = [];
}

public class ReservaAfectadaModel
{
    public int ReservaId { get; set; }
    public int ClienteId { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Viajeros { get; set; }
    public DateTime VenceEn { get; set; }

    /// <summary>ida o vuelta.</summary>
    public string Uso { get; set; } = string.Empty;
}
