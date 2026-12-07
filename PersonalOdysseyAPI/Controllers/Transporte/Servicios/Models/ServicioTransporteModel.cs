using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Transporte.Servicios.Models;

public class ServicioTransporteModel
{
    public int ServicioId { get; set; }
    public int OrigenId { get; set; }
    public string Origen { get; set; } = string.Empty;
    public int DestinoId { get; set; }
    public string Destino { get; set; } = string.Empty;
    public int MedioId { get; set; }
    public string MedioCodigo { get; set; } = string.Empty;
    public string Medio { get; set; } = string.Empty;
    public string Operador { get; set; } = string.Empty;
    public string? Contacto { get; set; }
    public bool Activo { get; set; }
}

public class ListarServiciosModel : ConsultaPaginadaModel
{
    public int? OrigenId { get; set; }
    public int? DestinoId { get; set; }
    public int? MedioId { get; set; }
    public bool? Activo { get; set; }
}

public class CrearServicioModel
{
    [Range(1, int.MaxValue)]
    public int OrigenId { get; set; }

    [Range(1, int.MaxValue)]
    public int DestinoId { get; set; }

    [Range(1, int.MaxValue)]
    public int MedioId { get; set; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Operador { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Contacto { get; set; }
}

public class ActualizarServicioModel
{
    [StringLength(150, MinimumLength = 2)]
    public string? Operador { get; set; }

    [StringLength(300)]
    public string? Contacto { get; set; }

    public bool? Activo { get; set; }
}
