using System.Text.Json.Serialization;

namespace PersonalOdysseyAPI.Controllers.Catalogos.Models;

public class CatalogoItemModel
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Solo para el catálogo de impuestos.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? TasaPorcentaje { get; set; }
}
