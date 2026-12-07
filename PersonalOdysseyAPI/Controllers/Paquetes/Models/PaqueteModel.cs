using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Paquetes.Models;

public class FiltroPaquetesAdminModel : ConsultaPaginadaModel
{
    public int? DestinoId { get; set; }
    public bool? Publicado { get; set; }
    public string? Q { get; set; }
}

public class PaqueteResumenModel
{
    public int PaqueteId { get; set; }
    public int DestinoId { get; set; }
    public string DestinoNombre { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int NochesBase { get; set; }
    public bool Personalizable { get; set; }
    public bool Publicado { get; set; }
    public int SalidasPublicadas { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class PaqueteDetalleModel
{
    public int PaqueteId { get; set; }
    public int DestinoId { get; set; }
    public string DestinoNombre { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int NochesBase { get; set; }
    public bool Personalizable { get; set; }
    public bool Publicado { get; set; }
    public int TotalSalidas { get; set; }
    public int SalidasPublicadas { get; set; }
    public int TotalImagenes { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}

public class CrearPaqueteModel
{
    [Required]
    public int DestinoId { get; set; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Descripcion { get; set; }

    [Range(1, 60)]
    public int NochesBase { get; set; }

    public bool Personalizable { get; set; }
}

public class ActualizarPaqueteModel
{
    public int? DestinoId { get; set; }

    [StringLength(150, MinimumLength = 2)]
    public string? Nombre { get; set; }

    [StringLength(4000)]
    public string? Descripcion { get; set; }

    [Range(1, 60)]
    public int? NochesBase { get; set; }

    public bool? Personalizable { get; set; }
}

public class PublicarPaqueteModel
{
    [Required]
    public bool? Publicado { get; set; }
}

public class PublicacionPaqueteModel
{
    public int PaqueteId { get; set; }
    public bool Publicado { get; set; }
    public int SalidasVendibles { get; set; }
}
