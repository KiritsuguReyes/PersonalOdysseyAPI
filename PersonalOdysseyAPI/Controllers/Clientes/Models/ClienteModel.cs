using System.ComponentModel.DataAnnotations;
using PersonalOdysseyAPI.Models;

namespace PersonalOdysseyAPI.Controllers.Clientes.Models;

public class FiltroClientesModel : ConsultaPaginadaModel
{
    /// <summary>Busca por nombre, correo o teléfono.</summary>
    public string? Q { get; set; }

    public int? CategoriaId { get; set; }
}

public class ClienteAdminModel
{
    public int ClienteId { get; set; }
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public bool Activo { get; set; }
    public int CategoriaClienteId { get; set; }
    public string CategoriaCodigo { get; set; } = string.Empty;
    public string CategoriaNombre { get; set; } = string.Empty;
    public int TotalReservas { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class CambiarCategoriaClienteModel
{
    [Required]
    public int? CategoriaClienteId { get; set; }
}
