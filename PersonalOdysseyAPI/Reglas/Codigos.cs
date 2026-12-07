using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Códigos estables de los catálogos sembrados en la base. Los IDs se resuelven por código en tiempo de ejecución.
/// </summary>
public static class EstadosReservaCodigo
{
    public const string Pendiente = "pendiente";
    public const string Confirmada = "confirmada";
    public const string Rechazada = "rechazada";
    public const string Vencida = "vencida";
    public const string Cancelada = "cancelada";
    public const string Completada = "completada";

    /// <summary>Estados en los que la reserva conserva cupos apartados.</summary>
    public static readonly string[] ConCupoApartado = [Pendiente, Confirmada];
}

public static class EstadosPagoCodigo
{
    public const string Pendiente = "pendiente";
    public const string Autorizado = "autorizado";
    public const string Cobrado = "cobrado";
    public const string Fallido = "fallido";
    public const string Anulado = "anulado";
    public const string Reembolsado = "reembolsado";
}

public static class TiposEventoCodigo
{
    public const string Solicitud = "solicitud";
    public const string Confirmacion = "confirmacion";
    public const string Rechazo = "rechazo";
    public const string Vencimiento = "vencimiento";
    public const string Cancelacion = "cancelacion";
    public const string Incidente = "incidente";
    public const string CambioItinerario = "cambio_itinerario";
    public const string Reembolso = "reembolso";
    public const string Finalizacion = "finalizacion";
}

public static class OrigenesEventoCodigo
{
    public const string Cliente = "cliente";
    public const string Empleado = "empleado";
    public const string Sistema = "sistema";
}

public static class ModalidadesCodigo
{
    public const string Predeterminada = "predeterminada";
    public const string Modificada = "modificada";
    public const string DesdeCero = "desde_cero";

    public static readonly string[] Todas = [Predeterminada, Modificada, DesdeCero];
}

public static class TiposOpcionCodigo
{
    public const string PlanHotel = "plan_hotel";
    public const string Ida = "ida";
    public const string Vuelta = "vuelta";
    public const string Noches = "noches";
}

public static class EstadosSalidaCodigo
{
    public const string Programada = "programada";
    public const string Suspendida = "suspendida";
    public const string Cancelada = "cancelada";
    public const string Realizada = "realizada";
}

public static class MonedasCodigo
{
    public const string Lempira = "HNL";
}

public static class CategoriasClienteCodigo
{
    public const string Normal = "normal";
}

/// <summary>
/// Claves de personal_odyssey_configuracion.configuraciones.
/// </summary>
public static class ClavesConfiguracion
{
    public const string PlazoAprobacionMinutos = "plazo_aprobacion_minutos";
    public const string TerminosCondiciones = "terminos_condiciones";
    public const string PoliticaCancelacion = "politica_cancelacion";
    public const string CorreoContacto = "correo_contacto";
    public const string TelefonoContacto = "telefono_contacto";

    public const int PlazoAprobacionPorDefecto = 1440;
}

/// <summary>
/// Los catálogos con Codigo comparten esta interfaz (ver DB/Extensiones) para buscarlos por código.
/// </summary>
public interface ICatalogoCodigo
{
    int Id { get; set; }
    string Codigo { get; set; }
    string Nombre { get; set; }
    bool Eliminado { get; set; }
}

public static class CatalogoCodigoExtensions
{
    // Los catálogos de estados y tipos no cambian en ejecución: se guarda el ID de cada código ya consultado.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type, string), int> Cache = new();

    /// <summary>
    /// Devuelve el ID de un registro de catálogo por su código. Lanza si el catálogo no está sembrado.
    /// </summary>
    public static async Task<int> IdCatalogoAsync<T>(this PersonalOdysseyEntities db, string codigo, CancellationToken ct)
        where T : class, ICatalogoCodigo
    {
        if (Cache.TryGetValue((typeof(T), codigo), out var guardado))
            return guardado;

        var id = await db.Set<T>().AsNoTracking()
            .Where(x => x.Codigo == codigo && !x.Eliminado)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync(ct);

        if (id is null)
            throw new InvalidOperationException($"No existe el código '{codigo}' en {typeof(T).Name}.");

        Cache[(typeof(T), codigo)] = id.Value;
        return id.Value;
    }
}
