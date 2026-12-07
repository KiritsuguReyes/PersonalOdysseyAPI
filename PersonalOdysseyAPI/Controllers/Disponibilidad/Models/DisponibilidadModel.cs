using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Controllers.Disponibilidad.Models;

public class BuscarHotelesModel
{
    [Required]
    public int? DestinoId { get; set; }

    [Required]
    public DateTime? Entrada { get; set; }

    [Required]
    public DateTime? Salida { get; set; }

    [Range(1, 25)]
    public int Habitaciones { get; set; } = 1;

    [Range(1, 50)]
    public int Viajeros { get; set; } = 1;

    public int? TipoAlimentacionId { get; set; }
}

public class HotelDisponibleModel
{
    public int HotelId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }

    /// <summary>Habitaciones libres en la noche más ocupada del rango.</summary>
    public int HabitacionesDisponibles { get; set; }

    public List<PlanDisponibleModel> Planes { get; set; } = [];
}

public class PlanDisponibleModel
{
    public int PlanHotelId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int TipoAlimentacionId { get; set; }
    public string Alimentacion { get; set; } = string.Empty;
    public decimal TarifaNoche { get; set; }

    /// <summary>Tarifa de referencia de la estancia: tarifa por noche × noches × habitaciones.</summary>
    public decimal TarifaEstancia { get; set; }
}

public class BuscarTransporteModel
{
    [Required]
    public int? OrigenId { get; set; }

    [Required]
    public int? DestinoId { get; set; }

    [Required]
    public DateTime? Desde { get; set; }

    public DateTime? Hasta { get; set; }

    [Range(1, 50)]
    public int Viajeros { get; set; } = 1;

    public int? MedioId { get; set; }
}

public class SalidaTransporteDisponibleModel
{
    public int SalidaId { get; set; }
    public int ServicioId { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Medio { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime SaleEn { get; set; }
    public DateTime LlegaEn { get; set; }
    public decimal TarifaPersona { get; set; }
    public int AsientosDisponibles { get; set; }
}

public class CotizacionRespuestaModel
{
    public CotizacionModel Cotizacion { get; set; } = new();
    public string? RtnComprador { get; set; }
    public string TokenCotizacion { get; set; } = string.Empty;
    public DateTime ExpiraEn { get; set; }
}
