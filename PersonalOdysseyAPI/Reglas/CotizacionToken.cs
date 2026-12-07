using PersonalOdysseyAPI.Controllers.Disponibilidad.Models;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Token de cotización: firma la selección normalizada, el cliente y el total mostrado. Vence en pocos minutos.
/// </summary>
public static class CotizacionToken
{
    private const string Proposito = "cotizacion";
    public static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(20);

    public class Contenido
    {
        public int ClienteId { get; set; }
        public SeleccionViajeModel Seleccion { get; set; } = new();
        public string? RtnComprador { get; set; }
        public decimal TotalAPagar { get; set; }
        public DateTime Expira { get; set; }
    }

    public static (string Token, DateTime Expira) Emitir(int clienteId, CotizacionModel cotizacion, string? rtn)
    {
        var expira = HoraHonduras.Ahora().Add(Vigencia);
        var token = TokenFirmado.Firmar(Proposito, new Contenido
        {
            ClienteId = clienteId,
            Seleccion = Cotizador.Normalizar(cotizacion),
            RtnComprador = rtn,
            TotalAPagar = cotizacion.TotalAPagar,
            Expira = expira
        });

        return (token, expira);
    }

    /// <summary>Devuelve el contenido si la firma es válida. La vigencia y el cliente los revisa quien llama.</summary>
    public static Contenido? Leer(string? token) => TokenFirmado.Leer<Contenido>(Proposito, token);
}
