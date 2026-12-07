using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Ofertas.Models;

public class OfertaModel
{
    public int OfertaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int? PaqueteId { get; set; }
    public int? SalidaPaqueteId { get; set; }
    public string PaqueteNombre { get; set; } = string.Empty;
    public DateTime? SalidaEntrada { get; set; }
    public decimal DescuentoPersona { get; set; }
    public int MinimoViajeros { get; set; }
    public DateTime VigenteDesde { get; set; }
    public DateTime VigenteHasta { get; set; }
    public bool Activa { get; set; }

    /// <summary>vigente, futura, vencida o desactivada.</summary>
    public string Situacion { get; set; } = string.Empty;
}

public class ListarOfertasAdminModel : ConsultaPaginadaModel
{
    public int? PaqueteId { get; set; }
    public int? SalidaPaqueteId { get; set; }
    public bool? Activa { get; set; }

    /// <summary>Ofertas cuya vigencia termina en esta fecha o después.</summary>
    public DateTime? Desde { get; set; }

    /// <summary>Ofertas cuya vigencia empieza en esta fecha o antes.</summary>
    public DateTime? Hasta { get; set; }
}

public class CrearOfertaModel
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Paquete al que aplica la promoción general. Indicá este o SalidaPaqueteId.</summary>
    public int? PaqueteId { get; set; }

    /// <summary>Salida específica a la que aplica la promoción. Indicá este o PaqueteId.</summary>
    public int? SalidaPaqueteId { get; set; }

    /// <summary>Lempiras que se descuentan por viajero.</summary>
    public decimal DescuentoPersona { get; set; }

    public int MinimoViajeros { get; set; } = 1;

    [Required]
    public DateTime? VigenteDesde { get; set; }

    [Required]
    public DateTime? VigenteHasta { get; set; }
}

public class ActualizarOfertaModel
{
    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    public decimal? DescuentoPersona { get; set; }

    public int? MinimoViajeros { get; set; }

    public DateTime? VigenteDesde { get; set; }

    public DateTime? VigenteHasta { get; set; }

    public bool? Activa { get; set; }
}
