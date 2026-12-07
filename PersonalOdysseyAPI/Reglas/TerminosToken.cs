namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Token de términos: liga la aceptación del cliente a la versión exacta de términos y política que se le mostró.
/// Lo emite GET api/configuracion/publica y lo verifica POST api/reservas.
/// </summary>
public static class TerminosToken
{
    private const string Proposito = "terminos";
    public static readonly TimeSpan Vigencia = TimeSpan.FromHours(24);

    public class Contenido
    {
        public string HashTerminos { get; set; } = string.Empty;
        public DateTime Expira { get; set; }
    }

    /// <summary>Texto que se copia en reservas.terminos_aceptados.</summary>
    public static string TextoAceptado(string terminos, string politica) =>
        $"TÉRMINOS Y CONDICIONES\n{terminos}\n\nPOLÍTICA DE CANCELACIÓN\n{politica}";

    public static string Emitir(string terminos, string politica) =>
        TokenFirmado.Firmar(Proposito, new Contenido
        {
            HashTerminos = TokenFirmado.HashTexto(TextoAceptado(terminos, politica)),
            Expira = HoraHonduras.Ahora().Add(Vigencia)
        });

    /// <summary>
    /// True si el token es auténtico, está vigente y corresponde al texto actual.
    /// </summary>
    public static bool EsValido(string? token, string terminos, string politica)
    {
        var contenido = TokenFirmado.Leer<Contenido>(Proposito, token);
        return contenido is not null
               && contenido.Expira >= HoraHonduras.Ahora()
               && contenido.HashTerminos == TokenFirmado.HashTexto(TextoAceptado(terminos, politica));
    }
}
