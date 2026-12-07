using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.ImagenesPaquete.Models;

public class ImagenPaqueteModel
{
    public int ImagenId { get; set; }
    public int PaqueteId { get; set; }
    public string ReferenciaArchivo { get; set; } = string.Empty;
    public string? TextoAlternativo { get; set; }
    public int Orden { get; set; }
}

public class AgregarImagenPaqueteModel
{
    /// <summary>Imagen JPG, PNG o WEBP de hasta 5 MB.</summary>
    [Required]
    public IFormFile? Archivo { get; set; }

    [StringLength(300)]
    public string? TextoAlternativo { get; set; }
}

public class EditarImagenPaqueteModel
{
    [Required, StringLength(300)]
    public string? TextoAlternativo { get; set; }
}

public class OrdenarImagenesPaqueteModel
{
    /// <summary>Todos los IDs de las imágenes activas en el orden deseado.</summary>
    [Required, MinLength(1)]
    public List<int> ImagenIds { get; set; } = [];
}
