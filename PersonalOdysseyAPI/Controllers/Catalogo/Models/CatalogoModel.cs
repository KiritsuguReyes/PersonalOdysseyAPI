using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Catalogo.Models;

public class FiltroDestinosModel : ConsultaPaginadaModel
{
    [StringLength(100)]
    public string? Q { get; set; }
}

public class DestinoPublicoModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
}

public class FiltroPaquetesModel : ConsultaPaginadaModel
{
    public int? DestinoId { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }

    [Range(1, 50)]
    public int? Viajeros { get; set; }
}

public class PaqueteResumenModel
{
    public int PaqueteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int DestinoId { get; set; }
    public string Destino { get; set; } = string.Empty;
    public int NochesBase { get; set; }
    public bool Personalizable { get; set; }
    public DateTime? ProximaSalida { get; set; }
    public decimal? PrecioDesde { get; set; }
    public string? Portada { get; set; }
}

public class PaqueteDetalleModel
{
    public int PaqueteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int DestinoId { get; set; }
    public string Destino { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public int NochesBase { get; set; }
    public bool Personalizable { get; set; }
    public List<ImagenCarruselModel> Imagenes { get; set; } = [];
}

public class ImagenCarruselModel
{
    public int ImagenId { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public string? TextoAlternativo { get; set; }
    public int Orden { get; set; }
}

public class FiltroSalidasPaqueteModel : ConsultaPaginadaModel
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }

    [Range(1, 50)]
    public int? Viajeros { get; set; }

    [Range(1, 25)]
    public int? Habitaciones { get; set; }
}

public class SalidaPaqueteResumenModel
{
    public int SalidaId { get; set; }
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public DateTime SaleIdaEn { get; set; }
    public DateTime SaleVueltaEn { get; set; }
    public decimal PrecioBasePersona { get; set; }

    /// <summary>Resultado de la consulta de cupo para Viajeros y Habitaciones (1 si no se indican).</summary>
    public bool Disponible { get; set; }
}

public class FiltroSalidaPaqueteModel
{
    [Range(1, 50)]
    public int? Viajeros { get; set; }
}

public class SalidaPaqueteDetalleModel
{
    public int SalidaId { get; set; }
    public int PaqueteId { get; set; }
    public string Paquete { get; set; } = string.Empty;
    public bool Personalizable { get; set; }
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Noches { get; set; }
    public int HotelId { get; set; }
    public string Hotel { get; set; } = string.Empty;
    public string? DireccionHotel { get; set; }
    public int PlanHotelId { get; set; }
    public string Plan { get; set; } = string.Empty;
    public string Alimentacion { get; set; } = string.Empty;
    public TramoPublicoModel Ida { get; set; } = new();
    public TramoPublicoModel Vuelta { get; set; } = new();
    public decimal PrecioBasePersona { get; set; }
    public bool? Disponible { get; set; }
    public List<OpcionPublicaModel> Opciones { get; set; } = [];
}

public class TramoPublicoModel
{
    public int SalidaId { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Medio { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime SaleEn { get; set; }
    public DateTime LlegaEn { get; set; }
}

public class OpcionPublicaModel
{
    public int OpcionId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string TipoNombre { get; set; } = string.Empty;
    public int? PlanHotelId { get; set; }
    public string? Plan { get; set; }
    public int? SalidaTransporteId { get; set; }
    public DateTime? SaleEn { get; set; }
    public int? NochesAdicionales { get; set; }
    public decimal AjustePersona { get; set; }
}

public class FiltroOfertasPublicasModel
{
    public int? PaqueteId { get; set; }
    public int? SalidaPaqueteId { get; set; }

    [Range(1, 50)]
    public int? Viajeros { get; set; }
}

public class OfertaPublicaModel
{
    public int OfertaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int? PaqueteId { get; set; }
    public int? SalidaPaqueteId { get; set; }
    public string Paquete { get; set; } = string.Empty;
    public decimal DescuentoPersona { get; set; }
    public int MinimoViajeros { get; set; }
    public DateTime VigenteDesde { get; set; }
    public DateTime VigenteHasta { get; set; }
}
