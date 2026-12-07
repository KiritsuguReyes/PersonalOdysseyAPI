using System.ComponentModel.DataAnnotations;

namespace PersonalOdysseyAPI.Controllers.Hoteles.Cupos.Models;

public class ConsultarCupoHotelModel
{
    [Required]
    public DateTime? Desde { get; set; }

    /// <summary>Última noche incluida en la consulta.</summary>
    [Required]
    public DateTime? Hasta { get; set; }
}

public class CupoNocheModel
{
    /// <summary>Noche de hospedaje (00:00 hora de Honduras).</summary>
    public DateTime Noche { get; set; }

    /// <summary>False si la noche no tiene cupo registrado para la agencia.</summary>
    public bool Registrada { get; set; }

    public int CupoAsignado { get; set; }
    public int Ocupado { get; set; }
    public int Restante { get; set; }
    public bool Cerrado { get; set; }
}

public class CuposHotelModel
{
    public int HotelId { get; set; }
    public string HotelNombre { get; set; } = string.Empty;
    public List<CupoNocheModel> Noches { get; set; } = [];
}

public class GuardarCupoHotelModel
{
    [Required, MinLength(1), MaxLength(370)]
    public List<GuardarCupoNocheModel> Noches { get; set; } = [];
}

public class GuardarCupoNocheModel
{
    /// <summary>Noche a crear o actualizar; se guarda a las 00:00.</summary>
    [Required]
    public DateTime? Fecha { get; set; }

    [Range(0, 10000)]
    public int CupoAsignado { get; set; }

    public bool Cerrado { get; set; }
}
