using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Cancelación compartida por el cliente y el personal. Se llama con la reserva ya bloqueada y dentro de la transacción.
/// Pendiente: libera cupo y anula la autorización. Confirmada (antes de salir): libera cupo y reembolsa según política.
/// </summary>
public static class CancelacionReserva
{
    public record Resultado(bool Exito, int Status, string? ErrorCode, string? Mensaje, string? ResultadoPago, decimal Reembolsado);

    public static async Task<Resultado> CancelarAsync(
        PersonalOdysseyEntities db, Reserva reserva, string origenCodigo, int autorUsuarioId, string motivo,
        bool esPersonal, bool reembolsoTotal, CancellationToken ct)
    {
        var ahora = HoraHonduras.Ahora();
        var estado = await ReservaReglas.CodigoEstadoAsync(db, reserva, ct);
        var saleEn = await db.SalidasTransportes.AsNoTracking()
            .Where(x => x.Id == reserva.TransporteIdaId).Select(x => x.SaleEn).FirstAsync(ct);

        if (estado == EstadosReservaCodigo.Pendiente)
        {
            await ReservaReglas.LiberarCuposAsync(db, reserva, ct);
            var anuladas = await ReservaReglas.AnularAutorizacionesAsync(db, reserva.Id, ct);
            await CerrarAsync(db, reserva, estado, origenCodigo, autorUsuarioId, motivo, "Se liberó el cupo y se anuló la autorización",
                0, anuladas, ct);

            return new Resultado(true, StatusCodes.Status200OK, null, null, "autorizacion_anulada", 0);
        }

        if (estado != EstadosReservaCodigo.Confirmada)
            return new Resultado(false, StatusCodes.Status409Conflict, "ESTADO_RESERVA_INVALIDO",
                $"Una reserva {estado} no se puede cancelar", null, 0);

        if (saleEn <= ahora)
            return new Resultado(false, StatusCodes.Status409Conflict, "VIAJE_INICIADO",
                "El viaje ya comenzó; la reserva no se puede cancelar", null, 0);

        if (!esPersonal && (saleEn - ahora).TotalHours < PoliticaCancelacion.HorasMinimasCliente)
            return new Resultado(false, StatusCodes.Status409Conflict, "POLITICA_NO_PERMITE",
                $"La política solo permite cancelar hasta {PoliticaCancelacion.HorasMinimasCliente} horas antes de la salida", null, 0);

        var cobrado = (await ReservaReglas.PagosCobradosAsync(db, reserva.Id, ct)).Sum(x => x.Monto - x.MontoReembolsado);
        var porcentaje = reembolsoTotal ? 100m : PoliticaCancelacion.PorcentajeReembolso(saleEn, ahora);
        var aReembolsar = Cotizador.Redondear(cobrado * porcentaje / 100m);

        await ReservaReglas.LiberarCuposAsync(db, reserva, ct);
        var anuladasConfirmada = await ReservaReglas.AnularAutorizacionesAsync(db, reserva.Id, ct);
        var reembolsado = await ReservaReglas.ReembolsarAsync(db, reserva.Id, aReembolsar, ct);

        await CerrarAsync(db, reserva, estado, origenCodigo, autorUsuarioId, motivo,
            reembolsado > 0 ? $"Se liberó el cupo y se reembolsó el {porcentaje:0.##} % del cobro" : "Se liberó el cupo sin reembolso",
            reembolsado, anuladasConfirmada, ct);

        if (reembolsado > 0)
        {
            await ReservaReglas.AgregarEventoAsync(db, reserva, TiposEventoCodigo.Reembolso, origenCodigo, autorUsuarioId,
                motivo, $"Reembolso simulado de L {reembolsado:N2}",
                new { Porcentaje = porcentaje, Monto = reembolsado, MensajeCliente = $"Se registró un reembolso de L {reembolsado:N2}." }, ct);
        }

        return new Resultado(true, StatusCodes.Status200OK, null, null, reembolsado > 0 ? "reembolso" : "sin_reembolso", reembolsado);
    }

    private static async Task CerrarAsync(
        PersonalOdysseyEntities db, Reserva reserva, string estadoAnterior, string origenCodigo, int autorUsuarioId,
        string motivo, string accion, decimal reembolsado, int autorizacionesAnuladas, CancellationToken ct)
    {
        await ReservaReglas.CambiarEstadoAsync(db, reserva, EstadosReservaCodigo.Cancelada, ct);
        reserva.DecididaEn = HoraHonduras.Ahora();

        var mensaje = reembolsado > 0
            ? $"Tu reserva #{reserva.Id} fue cancelada. Reembolso registrado: L {reembolsado:N2}."
            : $"Tu reserva #{reserva.Id} fue cancelada.";

        await ReservaReglas.AgregarEventoAsync(db, reserva, TiposEventoCodigo.Cancelacion, origenCodigo, autorUsuarioId, motivo, accion,
            new
            {
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = EstadosReservaCodigo.Cancelada,
                AutorizacionesAnuladas = autorizacionesAnuladas,
                Reembolsado = reembolsado,
                MensajeCliente = mensaje
            }, ct);

        ReservaReglas.AgregarAviso(db, reserva, mensaje);
    }
}
