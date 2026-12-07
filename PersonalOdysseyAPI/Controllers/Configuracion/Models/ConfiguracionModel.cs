using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.Configuracion.Models;

public class ConfiguracionPublicaModel
{
    public string TerminosCondiciones { get; set; } = string.Empty;
    public string PoliticaCancelacion { get; set; } = string.Empty;
    public string? CorreoContacto { get; set; }
    public string? TelefonoContacto { get; set; }

    /// <summary>Token firmado de la versión mostrada de términos y política. Se envía al crear la reserva.</summary>
    public string TokenTerminos { get; set; } = string.Empty;

    public DateTime TokenTerminosExpira { get; set; }
}

public class ConfiguracionAdminModel
{
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public DateTime? FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}

public class ActualizarConfiguracionModel
{
    [Required(AllowEmptyStrings = true)]
    [StringLength(20000)]
    public string? Valor { get; set; }
}
