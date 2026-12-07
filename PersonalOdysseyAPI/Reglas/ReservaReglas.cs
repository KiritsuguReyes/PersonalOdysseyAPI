using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Operaciones de reserva que comparten el cliente, el personal y el job de vencimiento:
/// bloqueo de filas, cupos, historial, avisos y pagos simulados. Se llaman dentro de una transacción abierta.
/// Orden de bloqueo estable: reserva, noches de hotel (hotel_id, noche) y salidas de transporte (id).
/// </summary>
public static class ReservaReglas
{
    public static readonly JsonSerializerOptions JsonDetalle = new() { WriteIndented = false };

    /// <summary>
    /// Bloquea la fila de la reserva con FOR UPDATE y la devuelve con seguimiento de cambios.
    /// </summary>
    public static async Task<Reserva?> BloquearReservaAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct)
    {
        var filas = await db.Reservas.FromSql(
            $"""
            SELECT * FROM personal_odyssey_reservas.reservas
            WHERE id = {reservaId} FOR UPDATE
            """).ToListAsync(ct);

        return filas.SingleOrDefault(x => !x.Eliminado);
    }

    /// <summary>
    /// Bloquea las noches de hotel y las salidas de transporte de uno o varios usos, en orden estable.
    /// </summary>
    public static async Task<InventarioBloqueado> BloquearInventarioAsync(
        PersonalOdysseyEntities db, IEnumerable<UsoInventario> usos, CancellationToken ct)
    {
        var lista = usos.ToList();
        var inventario = new InventarioBloqueado();

        foreach (var uso in lista.OrderBy(x => x.HotelId).ThenBy(x => x.Entrada))
        {
            var entrada = HoraHonduras.ParametroSql("entrada", uso.Entrada.Date);
            var salida = HoraHonduras.ParametroSql("salida", uso.Salida.Date);
            var noches = await db.DisponibilidadHotels.FromSql(
                $"""
                SELECT * FROM personal_odyssey_catalogo.disponibilidad_hotel
                WHERE hotel_id = {uso.HotelId} AND noche >= {entrada} AND noche < {salida}
                ORDER BY noche FOR UPDATE
                """).ToListAsync(ct);

            foreach (var noche in noches)
                inventario.Noches[(noche.HotelId, noche.Noche.Date)] = noche;
        }

        var tramoIds = lista.SelectMany(x => new[] { x.IdaId, x.VueltaId }).Distinct().Order().ToArray();
        if (tramoIds.Length > 0)
        {
            var tramos = await db.SalidasTransportes.FromSql(
                $"""
                SELECT * FROM personal_odyssey_catalogo.salidas_transporte
                WHERE id = ANY({tramoIds}) ORDER BY id FOR UPDATE
                """).ToListAsync(ct);

            foreach (var tramo in tramos)
                inventario.Tramos[tramo.Id] = tramo;
        }

        return inventario;
    }

    /// <summary>
    /// Descuenta el cupo de un uso. Devuelve el motivo si algún renglón no alcanza; en ese caso no modifica nada.
    /// </summary>
    public static async Task<string?> ApartarAsync(
        PersonalOdysseyEntities db, InventarioBloqueado inventario, UsoInventario uso, CancellationToken ct)
    {
        var programadaId = await db.IdCatalogoAsync<EstadosSalidaTransporte>(EstadosSalidaCodigo.Programada, ct);
        var ahora = HoraHonduras.Ahora();

        var noches = new List<DisponibilidadHotel>();
        for (var noche = uso.Entrada.Date; noche < uso.Salida.Date; noche = noche.AddDays(1))
        {
            if (!inventario.Noches.TryGetValue((uso.HotelId, noche), out var fila) || fila.Eliminado || fila.Cerrado)
                return $"El hotel no tiene cupo habilitado para la noche del {noche:yyyy-MM-dd}";

            if (fila.CupoAgencia - fila.HabitacionesOcupadas < uso.Habitaciones)
                return $"No quedan habitaciones suficientes para la noche del {noche:yyyy-MM-dd}";

            noches.Add(fila);
        }

        foreach (var tramoId in new[] { uso.IdaId, uso.VueltaId })
        {
            if (!inventario.Tramos.TryGetValue(tramoId, out var tramo) || tramo.Eliminado
                || tramo.EstadoSalidaTransporteId != programadaId || tramo.SaleEn <= ahora)
                return $"La salida de transporte {tramoId} no está disponible";

            if (tramo.CupoAgencia - tramo.AsientosOcupados < uso.Viajeros)
                return $"No quedan asientos suficientes en la salida de transporte {tramoId}";
        }

        foreach (var fila in noches)
            fila.HabitacionesOcupadas += uso.Habitaciones;

        inventario.Tramos[uso.IdaId].AsientosOcupados += uso.Viajeros;
        inventario.Tramos[uso.VueltaId].AsientosOcupados += uso.Viajeros;
        return null;
    }

    /// <summary>
    /// Devuelve el cupo de un uso. Quien llama garantiza que el estado previo tenía cupo apartado,
    /// así la liberación ocurre una sola vez.
    /// </summary>
    public static void Liberar(InventarioBloqueado inventario, UsoInventario uso)
    {
        for (var noche = uso.Entrada.Date; noche < uso.Salida.Date; noche = noche.AddDays(1))
        {
            if (inventario.Noches.TryGetValue((uso.HotelId, noche), out var fila))
                fila.HabitacionesOcupadas = Math.Max(0, fila.HabitacionesOcupadas - uso.Habitaciones);
        }

        foreach (var tramoId in new[] { uso.IdaId, uso.VueltaId })
        {
            if (inventario.Tramos.TryGetValue(tramoId, out var tramo))
                tramo.AsientosOcupados = Math.Max(0, tramo.AsientosOcupados - uso.Viajeros);
        }
    }

    /// <summary>
    /// Bloquea el inventario de la reserva y devuelve sus cupos.
    /// </summary>
    public static async Task LiberarCuposAsync(PersonalOdysseyEntities db, Reserva reserva, CancellationToken ct)
    {
        var uso = UsoInventario.DeReserva(reserva);
        var inventario = await BloquearInventarioAsync(db, [uso], ct);
        Liberar(inventario, uso);
    }

    public static async Task<bool> TieneEstadoAsync(PersonalOdysseyEntities db, Reserva reserva, string codigo, CancellationToken ct) =>
        reserva.EstadoReservaId == await db.IdCatalogoAsync<EstadosReserva>(codigo, ct);

    public static async Task<string> CodigoEstadoAsync(PersonalOdysseyEntities db, Reserva reserva, CancellationToken ct) =>
        await db.EstadosReservas.AsNoTracking().Where(x => x.Id == reserva.EstadoReservaId).Select(x => x.Codigo).FirstAsync(ct);

    public static async Task CambiarEstadoAsync(PersonalOdysseyEntities db, Reserva reserva, string codigo, CancellationToken ct) =>
        reserva.EstadoReservaId = await db.IdCatalogoAsync<EstadosReserva>(codigo, ct);

    /// <summary>
    /// Agrega un evento al historial. Detalle se serializa a JSON; usá Interno=true para ocultarlo al cliente
    /// y MensajeCliente para el texto que verá en su panel.
    /// </summary>
    public static async Task<EventosReserva> AgregarEventoAsync(
        PersonalOdysseyEntities db, Reserva reserva, string tipoCodigo, string origenCodigo, int? autorUsuarioId,
        string? motivo, string? accionTomada, object? detalle, CancellationToken ct)
    {
        var evento = new EventosReserva
        {
            Reserva = reserva,
            TipoEventoReservaId = await db.IdCatalogoAsync<TiposEventoReserva>(tipoCodigo, ct),
            OrigenEventoReservaId = await db.IdCatalogoAsync<OrigenesEventoReserva>(origenCodigo, ct),
            AutorUsuarioId = autorUsuarioId,
            Motivo = Limpiar(motivo),
            AccionTomada = Limpiar(accionTomada),
            Detalle = JsonSerializer.Serialize(detalle ?? new { }, JsonDetalle)
        };

        db.EventosReservas.Add(evento);
        return evento;
    }

    public static void AgregarAviso(PersonalOdysseyEntities db, Reserva reserva, string mensaje)
    {
        db.Notificaciones.Add(new Notificacione
        {
            ClienteId = reserva.ClienteId,
            Reserva = reserva,
            Mensaje = mensaje,
            EnviadaEn = HoraHonduras.Ahora()
        });
    }

    /// <summary>
    /// Registra una autorización simulada. El simulador rechaza importes no positivos o superiores al límite.
    /// </summary>
    public static async Task<Pago?> AutorizarPagoAsync(
        PersonalOdysseyEntities db, Reserva reserva, decimal monto, string? referencia, CancellationToken ct)
    {
        if (monto <= 0 || monto > PagoSimulado.LimiteAutorizacion)
            return null;

        var pago = new Pago
        {
            Reserva = reserva,
            Monto = monto,
            EstadoPagoId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Autorizado, ct),
            ReferenciaSimulada = referencia ?? PagoSimulado.NuevaReferencia()
        };

        db.Pagos.Add(pago);
        return pago;
    }

    /// <summary>
    /// Anula las autorizaciones vigentes (pendientes o autorizadas) de la reserva y devuelve cuántas cambió.
    /// </summary>
    public static async Task<int> AnularAutorizacionesAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct)
    {
        var pendienteId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Pendiente, ct);
        var autorizadoId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Autorizado, ct);
        var anuladoId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Anulado, ct);

        var pagos = await db.Pagos
            .Where(x => x.ReservaId == reservaId && !x.Eliminado && (x.EstadoPagoId == pendienteId || x.EstadoPagoId == autorizadoId))
            .ToListAsync(ct);

        foreach (var pago in pagos)
            pago.EstadoPagoId = anuladoId;

        return pagos.Count;
    }

    public static async Task<Pago?> AutorizacionVigenteAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct)
    {
        var autorizadoId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Autorizado, ct);
        return await db.Pagos
            .Where(x => x.ReservaId == reservaId && !x.Eliminado && x.EstadoPagoId == autorizadoId)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Pagos cobrados de la reserva con saldo por reembolsar, del más reciente al más antiguo.
    /// </summary>
    public static async Task<List<Pago>> PagosCobradosAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct)
    {
        var cobradoId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Cobrado, ct);
        return await db.Pagos
            .Where(x => x.ReservaId == reservaId && !x.Eliminado && x.EstadoPagoId == cobradoId && x.MontoReembolsado < x.Monto)
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Reembolsa un importe sobre los pagos cobrados. Devuelve el importe efectivamente devuelto.
    /// </summary>
    public static async Task<decimal> ReembolsarAsync(PersonalOdysseyEntities db, int reservaId, decimal monto, CancellationToken ct)
    {
        if (monto <= 0)
            return 0;

        var reembolsadoId = await db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Reembolsado, ct);
        var restante = monto;

        foreach (var pago in await PagosCobradosAsync(db, reservaId, ct))
        {
            if (restante <= 0)
                break;

            var disponible = pago.Monto - pago.MontoReembolsado;
            var aplicado = Math.Min(disponible, restante);
            pago.MontoReembolsado += aplicado;
            restante -= aplicado;

            if (pago.MontoReembolsado >= pago.Monto)
                pago.EstadoPagoId = reembolsadoId;
        }

        return monto - restante;
    }

    /// <summary>
    /// Total a pagar con la misma fórmula que la vista resumen_importes_reserva.
    /// </summary>
    public static decimal TotalAPagar(decimal subtotal, IEnumerable<ImpuestosReserva> impuestos) =>
        subtotal + impuestos.Where(x => !x.Eliminado && !x.IncluidoEnSubtotal).Sum(x => x.Importe - x.ImporteExonerado);

    public static async Task<string> ConfiguracionAsync(PersonalOdysseyEntities db, string clave, CancellationToken ct) =>
        await db.Configuraciones.AsNoTracking()
            .Where(x => x.Clave == clave && !x.Eliminado)
            .Select(x => x.Valor)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

    public static async Task<int> PlazoAprobacionMinutosAsync(PersonalOdysseyEntities db, CancellationToken ct)
    {
        var valor = await ConfiguracionAsync(db, ClavesConfiguracion.PlazoAprobacionMinutos, ct);
        return int.TryParse(valor, out var minutos) && minutos > 0 ? minutos : ClavesConfiguracion.PlazoAprobacionPorDefecto;
    }

    /// <summary>
    /// Lee Interno y MensajeCliente del detalle de un evento.
    /// </summary>
    public static (bool Interno, string? MensajeCliente) LeerVisibilidad(string? detalle)
    {
        if (string.IsNullOrWhiteSpace(detalle))
            return (false, null);

        try
        {
            using var doc = JsonDocument.Parse(detalle);
            var raiz = doc.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object)
                return (false, null);

            var interno = raiz.TryGetProperty("Interno", out var i) && i.ValueKind == JsonValueKind.True;
            var mensaje = raiz.TryGetProperty("MensajeCliente", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
            return (interno, mensaje);
        }
        catch (JsonException)
        {
            return (false, null);
        }
    }

    public static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}

/// <summary>
/// Hotel, noches y tramos que una reserva o selección ocupa en el inventario.
/// </summary>
public record UsoInventario(int HotelId, DateTime Entrada, DateTime Salida, int Habitaciones, int IdaId, int VueltaId, int Viajeros)
{
    public static UsoInventario DeReserva(Reserva r) =>
        new(r.HotelId, r.Entrada, r.Salida, r.Habitaciones, r.TransporteIdaId, r.TransporteVueltaId, r.Viajeros);
}

public class InventarioBloqueado
{
    public Dictionary<(int HotelId, DateTime Noche), DisponibilidadHotel> Noches { get; } = new();
    public Dictionary<int, SalidasTransporte> Tramos { get; } = new();
}

public static class PagoSimulado
{
    /// <summary>Importe máximo que acepta el simulador de autorizaciones, en lempiras.</summary>
    public const decimal LimiteAutorizacion = 1_000_000m;

    public static string NuevaReferencia() => $"SIM-{Guid.NewGuid():N}"[..24].ToUpperInvariant();

    /// <summary>Referencia del primer intento de pago, derivada de la referencia de solicitud del cliente.</summary>
    public static string ReferenciaSolicitud(int clienteId, string referencia) => $"SOL-{clienteId}-{referencia.Trim()}";
}

/// <summary>
/// Política de cancelación aplicada en C#. El texto que ve el cliente se edita en configuraciones.
/// </summary>
public static class PoliticaCancelacion
{
    /// <summary>Horas mínimas antes de la salida para que el cliente cancele una reserva confirmada.</summary>
    public const int HorasMinimasCliente = 24;

    /// <summary>
    /// Porcentaje del cobro que se devuelve según la anticipación respecto a la salida de ida.
    /// </summary>
    public static decimal PorcentajeReembolso(DateTime saleEn, DateTime ahora)
    {
        var horas = (saleEn - ahora).TotalHours;
        if (horas >= 7 * 24)
            return 100m;
        if (horas >= 72)
            return 50m;
        return 0m;
    }
}
