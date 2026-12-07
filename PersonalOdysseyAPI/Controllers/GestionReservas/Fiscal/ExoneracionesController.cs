using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.GestionReservas.Models;
using PersonalOdysseyAPI.Controllers.Reservas;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.GestionReservas.Fiscal;

/// <summary>
/// Exoneraciones respaldadas por OCE o resolución de SEFIN, aplicadas por tributo antes del cobro.
/// </summary>
[ApiController]
public class ExoneracionesController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public ExoneracionesController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Aplica solo los importes respaldados de cada renglón fiscal (o rechaza la solicitud),
    /// recalcula el total y reemplaza la autorización simulada.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPut("api/gestion/reservas/{reservaId:int}/exoneraciones")]
    [ProducesResponseType<ApiResponse<ExoneracionResultadoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResolverExoneracion(int reservaId, ResolverExoneracionModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var aprobar = modelo.Decision == "aprobar";
        var oce = ReservaReglas.Limpiar(modelo.NumeroOrdenCompraExenta);
        var resolucion = ReservaReglas.Limpiar(modelo.NumeroResolucionExoneracion);

        if (aprobar && (modelo.Renglones is null || modelo.Renglones.Count == 0))
            return UnprocessableEntity(ApiResponse.Error("Indicá los renglones fiscales a exonerar", "RENGLONES_REQUERIDOS"));

        if (aprobar && oce is null && resolucion is null)
            return UnprocessableEntity(ApiResponse.Error("Indicá la OCE o la resolución que respalda la exoneración", "RESPALDO_REQUERIDO"));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            if ((await ReservaReglas.PagosCobradosAsync(_db, reserva.Id, ct)).Count > 0)
                return Conflict(ApiResponse.Error("La reserva ya tiene un cobro registrado", "PAGO_COBRADO"));

            if (!await ReservaReglas.TieneEstadoAsync(_db, reserva, EstadosReservaCodigo.Pendiente, ct))
                return Conflict(ApiResponse.Error("Solo se resuelven exoneraciones de reservas pendientes", "ESTADO_RESERVA_INVALIDO"));

            var renglones = await _db.ImpuestosReservas
                .Where(x => x.ReservaId == reserva.Id && !x.Eliminado)
                .ToListAsync(ct);

            if (aprobar)
            {
                var porId = renglones.ToDictionary(x => x.Id);
                foreach (var pedido in modelo.Renglones!)
                {
                    if (!porId.TryGetValue(pedido.ImpuestoReservaId, out var renglon))
                        return UnprocessableEntity(ApiResponse.Error($"El renglón {pedido.ImpuestoReservaId} no pertenece a la reserva", "RENGLON_INVALIDO"));

                    if (pedido.ImporteExonerado > renglon.Importe)
                        return UnprocessableEntity(ApiResponse.Error(
                            $"El respaldo no cubre el cargo del renglón {renglon.Id}: máximo L {renglon.Importe:N2}", "RESPALDO_INSUFICIENTE"));

                    if (renglon.IncluidoEnSubtotal && pedido.ImporteExonerado > 0)
                        return UnprocessableEntity(ApiResponse.Error(
                            $"El renglón {renglon.Id} está incluido en la tarifa y no se exonera por separado", "IMPUESTO_INCLUIDO"));
                }

                foreach (var pedido in modelo.Renglones!)
                {
                    var renglon = porId[pedido.ImpuestoReservaId];
                    renglon.ImporteExonerado = Cotizador.Redondear(pedido.ImporteExonerado);
                    renglon.NumeroOrdenCompraExenta = pedido.ImporteExonerado > 0 ? oce : null;
                    renglon.NumeroResolucionExoneracion = pedido.ImporteExonerado > 0 ? resolucion : null;
                }
            }
            else
            {
                foreach (var renglon in renglones)
                {
                    renglon.ImporteExonerado = 0;
                    renglon.NumeroOrdenCompraExenta = null;
                    renglon.NumeroResolucionExoneracion = null;
                }
            }

            var totalAPagar = ReservaReglas.TotalAPagar(reserva.Total ?? 0, renglones);
            var totalExonerado = renglones.Sum(x => x.ImporteExonerado);

            await ReservaReglas.AnularAutorizacionesAsync(_db, reserva.Id, ct);
            var pago = await ReservaReglas.AutorizarPagoAsync(_db, reserva, totalAPagar, null, ct);
            if (pago is null)
            {
                await transaction.RollbackAsync(ct);
                return UnprocessableEntity(ApiResponse.Error("El simulador no autorizó el nuevo importe", "AUTORIZACION_RECHAZADA"));
            }

            var mensaje = aprobar
                ? $"Aplicamos la exoneración a tu reserva #{reserva.Id}. Nuevo total a pagar: L {totalAPagar:N2}."
                : $"La solicitud de exoneración de tu reserva #{reserva.Id} no fue aprobada. Total a pagar: L {totalAPagar:N2}.";

            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.CambioItinerario, OrigenesEventoCodigo.Empleado, User.UsuarioId(),
                modelo.Motivo.Trim(), aprobar ? "Exoneración aplicada y autorización reemplazada" : "Exoneración rechazada",
                new
                {
                    Exoneracion = true,
                    modelo.Decision,
                    NumeroOrdenCompraExenta = oce,
                    NumeroResolucionExoneracion = resolucion,
                    Renglones = renglones.Select(x => new { x.Id, x.Importe, x.ImporteExonerado }),
                    TotalExonerado = totalExonerado,
                    TotalAPagar = totalAPagar,
                    MensajeCliente = mensaje
                }, ct);
            ReservaReglas.AgregarAviso(_db, reserva, mensaje);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var detalle = await ReservaConsultas.DetalleAsync(_db, _db.Reservas.Where(x => x.Id == reserva.Id), ct);
            return Ok(ApiResponse<ExoneracionResultadoModel>.Ok(new ExoneracionResultadoModel
            {
                ReservaId = reserva.Id,
                Impuestos = detalle!.Impuestos,
                Importes = detalle.Importes,
                NuevaAutorizacionId = pago.Id,
                MontoAutorizado = pago.Monto
            }, aprobar ? "Exoneración aplicada" : "Exoneración rechazada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
