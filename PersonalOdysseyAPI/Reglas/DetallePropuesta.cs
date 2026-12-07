using System.Text.Json;
using PersonalOdysseyAPI.Controllers.Disponibilidad.Models;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Detalle JSON de un evento cambio_itinerario que contiene una alternativa propuesta por el agente.
/// </summary>
public class DetallePropuesta
{
    public const string Pendiente = "pendiente";
    public const string Aceptada = "aceptada";
    public const string Declinada = "declinada";

    public bool Interno { get; set; }
    public string? MensajeCliente { get; set; }
    /// <summary>Marca el detalle como propuesta; los demás eventos no la traen.</summary>
    public bool Propuesta { get; set; }
    public string EstadoPropuesta { get; set; } = Pendiente;
    public DateTime VenceEn { get; set; }
    public SeleccionViajeModel Seleccion { get; set; } = new();
    public CotizacionModel Cotizacion { get; set; } = new();
    public decimal ImporteAnterior { get; set; }
    public decimal ImporteNuevo { get; set; }
    public decimal Diferencia { get; set; }
    public DateTime? RespondidaEn { get; set; }
    public string? MotivoRespuesta { get; set; }

    public static DetallePropuesta? Leer(string? detalle)
    {
        if (string.IsNullOrWhiteSpace(detalle))
            return null;

        try
        {
            var propuesta = JsonSerializer.Deserialize<DetallePropuesta>(detalle);
            return propuesta is { Propuesta: true } ? propuesta : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string Serializar() => JsonSerializer.Serialize(this, ReservaReglas.JsonDetalle);
}
