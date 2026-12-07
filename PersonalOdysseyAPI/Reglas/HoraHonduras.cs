using System.Text.Json;
using System.Text.Json.Serialization;
using Npgsql;
using NpgsqlTypes;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Las columnas de fecha son timestamp without time zone con hora local de Honduras.
/// Todas las fechas que viajan a PostgreSQL deben tener Kind Unspecified y estar en esa zona.
/// </summary>
public static class HoraHonduras
{
    private static readonly TimeZoneInfo Zona = BuscarZona();

    public static DateTime Ahora() => DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona), DateTimeKind.Unspecified);

    public static DateTime Hoy() => Ahora().Date;

    /// <summary>
    /// Lleva una fecha recibida a hora local de Honduras. Si trae zona (UTC o local del servidor) se convierte;
    /// si no trae zona se toma tal cual como hora de Honduras.
    /// </summary>
    public static DateTime Normalizar(DateTime fecha)
    {
        return fecha.Kind switch
        {
            DateTimeKind.Utc => DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(fecha, Zona), DateTimeKind.Unspecified),
            DateTimeKind.Local => DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(fecha, Zona), DateTimeKind.Unspecified),
            _ => fecha
        };
    }

    public static DateTime? Normalizar(DateTime? fecha) => fecha is null ? null : Normalizar(fecha.Value);

    /// <summary>
    /// Parámetro para SQL escrito a mano (FromSql). Npgsql infiere timestamptz para un DateTime y rechaza
    /// las fechas sin zona; las columnas son timestamp sin zona, así que el tipo se declara explícito.
    /// </summary>
    public static NpgsqlParameter ParametroSql(string nombre, DateTime fecha) =>
        new(nombre, NpgsqlDbType.Timestamp) { Value = DateTime.SpecifyKind(Normalizar(fecha), DateTimeKind.Unspecified) };

    private static TimeZoneInfo BuscarZona()
    {
        foreach (var id in new[] { "America/Tegucigalpa", "Central America Standard Time" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zona))
                return zona;
        }

        // Honduras no usa horario de verano: UTC-6 fijo
        return TimeZoneInfo.CreateCustomTimeZone("Honduras", TimeSpan.FromHours(-6), "Honduras", "Honduras");
    }
}

/// <summary>
/// Convierte las fechas JSON a hora local de Honduras sin zona. Una fecha con "Z" u offset se convierte;
/// una fecha sin zona se interpreta como hora de Honduras.
/// </summary>
public class FechaHondurasJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var texto = reader.GetString();
        if (string.IsNullOrWhiteSpace(texto))
            throw new JsonException("Fecha vacía");

        if (DateTimeOffset.TryParse(texto, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var conZona)
            && (texto.EndsWith('Z') || texto.EndsWith('z') || TieneOffset(texto)))
        {
            return HoraHonduras.Normalizar(conZona.UtcDateTime);
        }

        if (DateTime.TryParse(texto, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var sinZona))
        {
            return DateTime.SpecifyKind(sinZona, DateTimeKind.Unspecified);
        }

        throw new JsonException($"Fecha inválida: {texto}");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(DateTime.SpecifyKind(value, DateTimeKind.Unspecified).ToString("yyyy-MM-dd'T'HH:mm:ss"));
    }

    private static bool TieneOffset(string texto)
    {
        var t = texto.IndexOf('T');
        if (t < 0)
            return false;

        var hora = texto[(t + 1)..];
        return hora.Contains('+') || hora.Contains('-');
    }
}
