using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.Configuracion.Impuestos.Models;

public class ActualizarImpuestoModel
{
    /// <summary>Porcentaje de referencia: 15 representa el quince por ciento. Hasta 4 decimales.</summary>
    [Required]
    public decimal? TasaPorcentaje { get; set; }
}

public class ImpuestoModel
{
    public int ImpuestoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public decimal TasaPorcentaje { get; set; }
    public DateTime? FechaModificacion { get; set; }
}
