using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.GestionReservas.Models;
using PersonalOdysseyAPI.Controllers.Reservas;
using PersonalOdysseyAPI.Controllers.Reservas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.GestionReservas.Decisiones;

/// <summary>
/// Transiciones explícitas del agente. Cada acción bloquea la reserva, valida el estado y deja evento y aviso.
/// </summary>
[ApiController]
public class DecisionesReservaController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public DecisionesReservaController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Guarda las confirmaciones verificadas con hotel y transporte. Se puede registrar una y completar la otra después.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPut("api/gestion/reservas/{reservaId:int}/confirmaciones")]
    [ProducesResponseType<ApiResponse<ConfirmacionesModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RegistrarConfirmaciones(int reservaId, RegistrarConfirmacionesModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (modelo.FechaHotel is null && modelo.FechaTransporte is null)
            return BadRequest(ApiResponse.Error("Indicá FechaHotel, FechaTransporte o ambas", "CONFIRMACION_REQUERIDA"));

        var ahora = HoraHonduras.Ahora();
        var fechaHotel = HoraHonduras.Normalizar(modelo.FechaHotel);
        var fechaTransporte = HoraHonduras.Normalizar(modelo.FechaTransporte);
        if (fechaHotel > ahora || fechaTransporte > ahora)
            return BadRequest(ApiResponse.Error("La fecha de confirmación no puede ser futura", "FECHA_INVALIDA"));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            var error = await ValidarPendienteVigenteAsync(reserva, ct);
            if (error is not null)
                return error;

            if (fechaHotel is not null)
                reserva.HotelConfirmadoEn = fechaHotel;
            if (fechaTransporte is not null)
                reserva.TransporteConfirmadoEn = fechaTransporte;

            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Confirmacion, OrigenesEventoCodigo.Empleado, User.UsuarioId(),
                null, ReservaReglas.Limpiar(modelo.Nota) ?? "Confirmación de proveedor registrada",
                new { Interno = true, Proveedores = true, HotelConfirmadoEn = fechaHotel, TransporteConfirmadoEn = fechaTransporte }, ct);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<ConfirmacionesModel>.Ok(new ConfirmacionesModel
            {
                ReservaId = reserva.Id,
                HotelConfirmadoEn = reserva.HotelConfirmadoEn,
                TransporteConfirmadoEn = reserva.TransporteConfirmadoEn,
                ListaParaConfirmar = reserva.HotelConfirmadoEn is not null && reserva.TransporteConfirmadoEn is not null
            }));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Comprueba plazo, ambas confirmaciones, transporte y autorización vigente. Registra el cobro simulado y confirma.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPost("api/gestion/reservas/{reservaId:int}/confirmacion")]
    [ProducesResponseType<ApiResponse<ReservaEstadoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConfirmarReserva(int reservaId, ConfirmarReservaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            var error = await ValidarPendienteVigenteAsync(reserva, ct);
            if (error is not null)
                return error;

            if (reserva.HotelConfirmadoEn is null || reserva.TransporteConfirmadoEn is null)
                return Conflict(ApiResponse.Error("Falta registrar la confirmación del hotel o del transporte", "FALTA_CONFIRMACION_PROVEEDOR"));

            var programadaId = await _db.IdCatalogoAsync<EstadosSalidaTransporte>(EstadosSalidaCodigo.Programada, ct);
            var tramosProgramados = await _db.SalidasTransportes.AsNoTracking()
                .CountAsync(x => (x.Id == reserva.TransporteIdaId || x.Id == reserva.TransporteVueltaId)
                                 && x.EstadoSalidaTransporteId == programadaId && !x.Eliminado, ct);
            if (tramosProgramados < 2)
                return Conflict(ApiResponse.Error("Un tramo de transporte ya no está programado. Gestioná la contingencia", "TRANSPORTE_NO_DISPONIBLE"));

            var autorizacion = await ReservaReglas.AutorizacionVigenteAsync(_db, reserva.Id, ct);
            if (autorizacion is null)
                return Conflict(ApiResponse.Error("La reserva no tiene una autorización de pago vigente", "SIN_AUTORIZACION"));

            var totalAPagar = ReservaReglas.TotalAPagar(reserva.Total ?? 0,
                await _db.ImpuestosReservas.AsNoTracking().Where(x => x.ReservaId == reserva.Id).ToListAsync(ct));
            if (autorizacion.Monto != totalAPagar)
                return Conflict(ApiResponse.Error("La autorización no coincide con el total a pagar", "AUTORIZACION_DESACTUALIZADA"));

            autorizacion.EstadoPagoId = await _db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Cobrado, ct);
            await ReservaReglas.CambiarEstadoAsync(_db, reserva, EstadosReservaCodigo.Confirmada, ct);
            reserva.AgenteId = User.EmpleadoId();
            reserva.DecididaEn = HoraHonduras.Ahora();

            var mensaje = $"Tu reserva #{reserva.Id} está confirmada. Se registró el cobro de L {autorizacion.Monto:N2}.";
            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Confirmacion, OrigenesEventoCodigo.Empleado, User.UsuarioId(),
                null, ReservaReglas.Limpiar(modelo.Observacion) ?? "Reserva confirmada y cobro registrado",
                new
                {
                    EstadoAnterior = EstadosReservaCodigo.Pendiente,
                    EstadoNuevo = EstadosReservaCodigo.Confirmada,
                    PagoId = autorizacion.Id,
                    MontoCobrado = autorizacion.Monto,
                    MensajeCliente = mensaje
                }, ct);
            ReservaReglas.AgregarAviso(_db, reserva, mensaje);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<ReservaEstadoModel>.Ok(
                await ReservaConsultas.EstadoAsync(_db, reserva.Id, "cobrado", 0, ct), "Reserva confirmada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Rechaza una solicitud pendiente: libera cupos, anula la autorización, registra el motivo y avisa al cliente.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPost("api/gestion/reservas/{reservaId:int}/rechazo")]
    [ProducesResponseType<ApiResponse<ReservaEstadoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RechazarReserva(int reservaId, RechazarReservaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            if (!await ReservaReglas.TieneEstadoAsync(_db, reserva, EstadosReservaCodigo.Pendiente, ct))
                return Conflict(ApiResponse.Error("La solicitud ya fue atendida", "RESERVA_YA_ATENDIDA"));

            await ReservaReglas.LiberarCuposAsync(_db, reserva, ct);
            var anuladas = await ReservaReglas.AnularAutorizacionesAsync(_db, reserva.Id, ct);
            await ReservaReglas.CambiarEstadoAsync(_db, reserva, EstadosReservaCodigo.Rechazada, ct);
            reserva.AgenteId = User.EmpleadoId();
            reserva.DecididaEn = HoraHonduras.Ahora();

            var motivo = modelo.Motivo.Trim();
            var mensaje = $"Tu solicitud de reserva #{reserva.Id} fue rechazada. No se realizó ningún cobro.";
            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Rechazo, OrigenesEventoCodigo.Empleado, User.UsuarioId(),
                motivo, "Se liberó el cupo y se anuló la autorización",
                new
                {
                    EstadoAnterior = EstadosReservaCodigo.Pendiente,
                    EstadoNuevo = EstadosReservaCodigo.Rechazada,
                    AutorizacionesAnuladas = anuladas,
                    MensajeCliente = mensaje
                }, ct);
            ReservaReglas.AgregarAviso(_db, reserva, mensaje);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<ReservaEstadoModel>.Ok(
                await ReservaConsultas.EstadoAsync(_db, reserva.Id, "autorizacion_anulada", 0, ct), "Reserva rechazada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Cancela una reserva pendiente o confirmada antes del viaje. Aplica la política y registra al responsable.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPost("api/gestion/reservas/{reservaId:int}/cancelacion")]
    [ProducesResponseType<ApiResponse<ReservaEstadoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelarReservaGestion(int reservaId, CancelarReservaGestionModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            var resultado = await CancelacionReserva.CancelarAsync(_db, reserva, OrigenesEventoCodigo.Empleado, User.UsuarioId(),
                modelo.Motivo.Trim(), esPersonal: true, modelo.ReembolsoTotal, ct);

            if (!resultado.Exito)
                return StatusCode(resultado.Status, ApiResponse.Error(resultado.Mensaje!, resultado.ErrorCode!));

            reserva.AgenteId = User.EmpleadoId();

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<ReservaEstadoModel>.Ok(
                await ReservaConsultas.EstadoAsync(_db, reserva.Id, resultado.ResultadoPago, resultado.Reembolsado, ct), "Reserva cancelada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Marca como Completada una reserva confirmada cuyo viaje terminó.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPost("api/gestion/reservas/{reservaId:int}/finalizacion")]
    [ProducesResponseType<ApiResponse<ReservaEstadoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CompletarReserva(int reservaId, CompletarReservaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            if (!await PuedeCompletarAsync(reserva, ct))
                return Conflict(ApiResponse.Error("Solo se completa una reserva confirmada cuyo viaje ya terminó", "ESTADO_RESERVA_INVALIDO"));

            await ReservaReglas.CambiarEstadoAsync(_db, reserva, EstadosReservaCodigo.Completada, ct);

            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Finalizacion, OrigenesEventoCodigo.Empleado, User.UsuarioId(),
                null, ReservaReglas.Limpiar(modelo.Nota) ?? "Viaje completado",
                new
                {
                    EstadoAnterior = EstadosReservaCodigo.Confirmada,
                    EstadoNuevo = EstadosReservaCodigo.Completada,
                    MensajeCliente = "Tu viaje finalizó. ¡Gracias por viajar con Personal Odyssey!"
                }, ct);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<ReservaEstadoModel>.Ok(
                await ReservaConsultas.EstadoAsync(_db, reserva.Id, null, 0, ct), "Reserva completada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// La reserva debe estar Confirmada y la vuelta debe haber llegado.
    /// </summary>
    private async Task<bool> PuedeCompletarAsync(Reserva reserva, CancellationToken ct)
    {
        if (!await ReservaReglas.TieneEstadoAsync(_db, reserva, EstadosReservaCodigo.Confirmada, ct))
            return false;

        var llegaEn = await _db.SalidasTransportes.AsNoTracking()
            .Where(x => x.Id == reserva.TransporteVueltaId)
            .Select(x => x.LlegaEn)
            .FirstAsync(ct);

        return llegaEn <= HoraHonduras.Ahora();
    }

    /// <summary>
    /// La reserva debe seguir Pendiente y dentro del plazo de decisión.
    /// </summary>
    private async Task<IActionResult?> ValidarPendienteVigenteAsync(Reserva reserva, CancellationToken ct)
    {
        if (!await ReservaReglas.TieneEstadoAsync(_db, reserva, EstadosReservaCodigo.Pendiente, ct))
            return Conflict(ApiResponse.Error("La reserva dejó de estar pendiente", "ESTADO_RESERVA_INVALIDO"));

        if (reserva.VenceEn <= HoraHonduras.Ahora())
            return Conflict(ApiResponse.Error("Terminó el plazo de decisión de la reserva", "PLAZO_VENCIDO"));

        return null;
    }
}
