using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Paquetes.Salidas.Models;

public class FiltroSalidasPaqueteAdminModel : ConsultaPaginadaModel
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool? Publicada { get; set; }
}

public class TramoSalidaPaqueteModel
{
    public int SalidaTransporteId { get; set; }
    public int ServicioId { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime SaleEn { get; set; }
    public DateTime LlegaEn { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int CupoAgencia { get; set; }
    public int AsientosOcupados { get; set; }
}

public class SalidaPaqueteAdminModel
{
    public int SalidaId { get; set; }
    public int PaqueteId { get; set; }
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int PlanHotelId { get; set; }
    public string PlanNombre { get; set; } = string.Empty;
    public int HotelId { get; set; }
    public string HotelNombre { get; set; } = string.Empty;
    public bool PlanActivo { get; set; }
    public TramoSalidaPaqueteModel Ida { get; set; } = new();
    public TramoSalidaPaqueteModel Vuelta { get; set; } = new();
    public decimal PrecioBasePersona { get; set; }
    public bool Publicada { get; set; }
    public int OpcionesActivas { get; set; }
    public int ReservasActivas { get; set; }
}

public class CrearSalidaPaqueteModel
{
    [Required]
    public DateTime? Entrada { get; set; }

    [Required]
    public DateTime? Salida { get; set; }

    [Required]
    public int? PlanHotelId { get; set; }

    [Required]
    public int? IdaId { get; set; }

    [Required]
    public int? VueltaId { get; set; }

    [Required, Range(typeof(decimal), "0.01", "9999999999")]
    public decimal? PrecioBasePersona { get; set; }
}

public class ActualizarSalidaPaqueteModel
{
    public DateTime? Entrada { get; set; }
    public DateTime? Salida { get; set; }
    public int? PlanHotelId { get; set; }
    public int? IdaId { get; set; }
    public int? VueltaId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal? PrecioBasePersona { get; set; }
}

public class PublicarSalidaPaqueteModel
{
    [Required]
    public bool? Publicada { get; set; }
}

public class PublicacionSalidaPaqueteModel
{
    public int SalidaId { get; set; }
    public int PaqueteId { get; set; }
    public bool Publicada { get; set; }
}

/// <summary>
/// Generación de salidas semanales en lote, por ejemplo cada lunes con ida a las 07:00.
/// </summary>
public class GenerarSalidasPaqueteModel
{
    [Required]
    public DateTime? Desde { get; set; }

    [Required]
    public DateTime? Hasta { get; set; }

    /// <summary>Días ISO de la semana: 1 = lunes … 7 = domingo.</summary>
    [Required, MinLength(1)]
    public List<int> DiasIso { get; set; } = [];

    /// <summary>Hora local de partida del tramo de ida (por ejemplo 07:00).</summary>
    [Required]
    public TimeOnly? HoraIda { get; set; }

    /// <summary>Hora local de partida del tramo de vuelta.</summary>
    [Required]
    public TimeOnly? HoraVuelta { get; set; }

    [Range(1, 60)]
    public int Noches { get; set; }

    [Required]
    public int? ServicioIdaId { get; set; }

    [Required]
    public int? ServicioVueltaId { get; set; }

    [Required]
    public int? PlanHotelId { get; set; }

    [Required, Range(typeof(decimal), "0.01", "9999999999")]
    public decimal? PrecioBasePersona { get; set; }

    /// <summary>True para revisar el resultado sin crear filas.</summary>
    public bool SoloVistaPrevia { get; set; } = true;
}

public class ResultadoLoteSalidasModel
{
    public bool SoloVistaPrevia { get; set; }
    public int Creadas { get; set; }
    public int PorCrear { get; set; }
    public int Existentes { get; set; }
    public int Omitidas { get; set; }
    public List<FechaLoteModel> Fechas { get; set; } = [];
}

public class FechaLoteModel
{
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }

    /// <summary>creada, por_crear (vista previa), existente u omitida.</summary>
    public string Resultado { get; set; } = string.Empty;

    public string? Motivo { get; set; }
    public int? SalidaPaqueteId { get; set; }
    public int? IdaId { get; set; }
    public int? VueltaId { get; set; }
}
