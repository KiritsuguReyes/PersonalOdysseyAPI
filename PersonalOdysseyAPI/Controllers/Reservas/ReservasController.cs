using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Reservas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Reservas;

/// <summary>
/// Reservas del cliente autenticado. La creación coordina inventario, pago simulado, historial y avisos.
/// </summary>
[ApiController]
public class ReservasController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public ReservasController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Revalida la cotización y los términos, aparta cupos, simula la autorización y devuelve la reserva Pendiente.
    /// Repetir la misma ReferenciaSolicitud con la misma selección devuelve la reserva original.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpPost("api/reservas")]
    [ProducesResponseType<ApiResponse<ReservaDetalleModel>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResponse<ReservaDetalleModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CrearReserva(CrearReservaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!modelo.AceptoTerminos)
            return UnprocessableEntity(ApiResponse.Error("Debés aceptar los términos y la política de cancelación", "TERMINOS_NO_ACEPTADOS"));

        var clienteId = User.ClienteId();
        var ahora = HoraHonduras.Ahora();

        var cotizacion = CotizacionToken.Leer(modelo.TokenCotizacion);
        if (cotizacion is null || cotizacion.ClienteId != clienteId)
            return UnprocessableEntity(ApiResponse.Error("El token de cotización no es válido", "COTIZACION_INVALIDA"));

        var terminos = await ReservaReglas.ConfiguracionAsync(_db, ClavesConfiguracion.TerminosCondiciones, ct);
        var politica = await ReservaReglas.ConfiguracionAsync(_db, ClavesConfiguracion.PoliticaCancelacion, ct);
        if (!TerminosToken.EsValido(modelo.TokenTerminos, terminos, politica))
            return Conflict(ApiResponse.Error("Los términos cambiaron o el token venció. Volvé a consultarlos", "TERMINOS_DESACTUALIZADOS"));

        var referenciaPago = PagoSimulado.ReferenciaSolicitud(clienteId, modelo.ReferenciaSolicitud);
        var hashSeleccion = TokenFirmado.Hash(new { cotizacion.Seleccion, cotizacion.RtnComprador });

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Serializa los reintentos de la misma referencia para que solo uno descuente cupo
            await _db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ClaveBloqueo(referenciaPago)})", ct);

            var original = await BuscarReenvioAsync(referenciaPago, clienteId, ct);
            if (original is not null)
            {
                await transaction.RollbackAsync(ct);
                if (original.Value.Hash != hashSeleccion)
                    return Conflict(ApiResponse.Error("La referencia ya se usó con otra selección", "REFERENCIA_REUTILIZADA"));

                var existente = await ReservaConsultas.DetalleAsync(_db, _db.Reservas.Where(x => x.Id == original.Value.ReservaId), ct);
                return Ok(ApiResponse<ReservaDetalleModel>.Ok(existente!, "La solicitud ya estaba registrada"));
            }

            if (cotizacion.Expira < ahora)
                return Conflict(ApiResponse.Error("La cotización venció. Volvé a cotizar", "COTIZACION_VENCIDA"));

            // Se resuelve la selección para saber qué filas bloquear; el cupo se valida al apartar, ya bajo bloqueo
            var resultado = await Cotizador.CotizarAsync(_db, cotizacion.Seleccion, null, verificarCupo: false, ct);
            if (!resultado.Exito)
                return StatusCode(resultado.Status, ApiResponse.Error(resultado.Mensaje!, resultado.ErrorCode!));

            var nueva = resultado.Cotizacion!;
            var uso = new UsoInventario(nueva.HotelId, nueva.Entrada, nueva.Salida, nueva.Habitaciones,
                nueva.TransporteIda.SalidaId, nueva.TransporteVuelta.SalidaId, nueva.Viajeros);

            var inventario = await ReservaReglas.BloquearInventarioAsync(_db, [uso], ct);

            // Con el inventario bloqueado se recalcula: precio y promociones pudieron cambiar desde la cotización
            resultado = await Cotizador.CotizarAsync(_db, cotizacion.Seleccion, null, verificarCupo: false, ct);
            if (!resultado.Exito)
                return StatusCode(resultado.Status, ApiResponse.Error(resultado.Mensaje!, resultado.ErrorCode!));

            nueva = resultado.Cotizacion!;
            if (nueva.TotalAPagar != cotizacion.TotalAPagar)
                return Conflict(ApiResponse.Error(
                    $"El precio cambió: antes L {cotizacion.TotalAPagar:N2}, ahora L {nueva.TotalAPagar:N2}. Volvé a cotizar", "PRECIO_CAMBIO"));

            var errorCupo = await ReservaReglas.ApartarAsync(_db, inventario, uso, ct);
            if (errorCupo is not null)
                return Conflict(ApiResponse.Error(errorCupo, "CUPO_INSUFICIENTE"));

            var plazo = await ReservaReglas.PlazoAprobacionMinutosAsync(_db, ct);
            var venceEn = ahora.AddMinutes(plazo);
            if (venceEn > nueva.TransporteIda.SaleEn)
                venceEn = nueva.TransporteIda.SaleEn;

            var reserva = new Reserva
            {
                ClienteId = clienteId,
                RtnComprador = cotizacion.RtnComprador,
                ModalidadReservaId = await _db.IdCatalogoAsync<ModalidadesReserva>(nueva.Modalidad, ct),
                SalidaPaqueteId = nueva.SalidaPaqueteId,
                HotelId = nueva.HotelId,
                PlanHotelId = nueva.PlanHotelId,
                Entrada = nueva.Entrada,
                Salida = nueva.Salida,
                TransporteIdaId = nueva.TransporteIda.SalidaId,
                TransporteVueltaId = nueva.TransporteVuelta.SalidaId,
                Viajeros = nueva.Viajeros,
                Habitaciones = nueva.Habitaciones,
                OfertaId = nueva.OfertaId,
                PrecioBrutoPersona = nueva.PrecioBrutoPersona,
                DescuentoPersona = nueva.DescuentoPersona,
                MonedaId = await _db.IdCatalogoAsync<Moneda>(MonedasCodigo.Lempira, ct),
                EstadoReservaId = await _db.IdCatalogoAsync<EstadosReserva>(EstadosReservaCodigo.Pendiente, ct),
                VenceEn = venceEn,
                TerminosAceptados = TerminosToken.TextoAceptado(terminos, politica)
            };

            _db.Reservas.Add(reserva);
            AgregarImpuestos(reserva, nueva.Impuestos);

            var pago = await ReservaReglas.AutorizarPagoAsync(_db, reserva, nueva.TotalAPagar, referenciaPago, ct);
            if (pago is null)
            {
                await transaction.RollbackAsync(ct);
                return UnprocessableEntity(ApiResponse.Error("El simulador no autorizó el pago", "AUTORIZACION_RECHAZADA"));
            }

            var usuarioId = User.UsuarioId();
            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Solicitud, OrigenesEventoCodigo.Cliente, usuarioId,
                null, "Se apartó el cupo y se autorizó el pago",
                new
                {
                    EstadoNuevo = EstadosReservaCodigo.Pendiente,
                    cotizacion.Seleccion,
                    HashSeleccion = hashSeleccion,
                    modelo.ReferenciaSolicitud,
                    nueva.TotalAPagar,
                    MensajeCliente = "Recibimos tu solicitud. Un agente la revisará antes del plazo indicado."
                }, ct);

            if (modelo.RespaldoFiscal is { } respaldo
                && (ReservaReglas.Limpiar(respaldo.NumeroOrdenCompraExenta) ?? ReservaReglas.Limpiar(respaldo.NumeroResolucionExoneracion)) is not null)
            {
                await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Solicitud, OrigenesEventoCodigo.Cliente, usuarioId,
                    "Solicitud de exoneración", null,
                    new
                    {
                        Interno = true,
                        RespaldoFiscal = new
                        {
                            NumeroOrdenCompraExenta = ReservaReglas.Limpiar(respaldo.NumeroOrdenCompraExenta),
                            NumeroResolucionExoneracion = ReservaReglas.Limpiar(respaldo.NumeroResolucionExoneracion),
                            Nota = ReservaReglas.Limpiar(respaldo.Nota)
                        }
                    }, ct);
            }

            await _db.SaveChangesAsync(ct);

            // El número de reserva se conoce al guardar
            ReservaReglas.AgregarAviso(_db, reserva,
                $"Recibimos tu solicitud de reserva #{reserva.Id}. Tiene plazo de aprobación hasta {venceEn:dd/MM/yyyy HH:mm}.");

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var detalle = await ReservaConsultas.DetalleAsync(_db, _db.Reservas.Where(x => x.Id == reserva.Id), ct);
            return Created($"/api/reservas/{reserva.Id}", ApiResponse<ReservaDetalleModel>.Ok(detalle!, "Solicitud registrada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Historial de reservas del cliente autenticado.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpGet("api/reservas")]
    [ProducesResponseType<ApiResponse<PaginaModel<ReservaResumenModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMisReservas([FromQuery] FiltroMisReservasModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var clienteId = User.ClienteId();
        var reservas = _db.Reservas.AsNoTracking().Where(x => x.ClienteId == clienteId && !x.Eliminado);

        var estado = ReservaReglas.Limpiar(filtro.Estado)?.ToLowerInvariant();
        if (estado is not null)
            reservas = reservas.Where(x => x.EstadoReserva.Codigo == estado);

        if (filtro.Desde is not null)
        {
            var desde = HoraHonduras.Normalizar(filtro.Desde.Value).Date;
            reservas = reservas.Where(x => x.Entrada >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var hasta = HoraHonduras.Normalizar(filtro.Hasta.Value).Date.AddDays(1);
            reservas = reservas.Where(x => x.Entrada < hasta);
        }

        var pagina = await ReservaConsultas.Resumenes(_db, reservas)
            .OrderByDescending(x => x.FechaSolicitud).ThenByDescending(x => x.ReservaId)
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<ReservaResumenModel>>.Ok(pagina));
    }

    /// <summary>
    /// Itinerario, estado, vigencia, importes e impuestos de una reserva propia.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpGet("api/reservas/{reservaId:int}")]
    [ProducesResponseType<ApiResponse<ReservaDetalleModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerMiReserva(int reservaId, CancellationToken ct)
    {
        var detalle = await ReservaConsultas.DetalleAsync(_db, MisReservas().Where(x => x.Id == reservaId), ct);
        if (detalle is null)
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        return Ok(ApiResponse<ReservaDetalleModel>.Ok(detalle));
    }

    /// <summary>
    /// Eventos visibles para el cliente en orden cronológico.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpGet("api/reservas/{reservaId:int}/eventos")]
    [ProducesResponseType<ApiResponse<PaginaModel<EventoPublicoModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMisEventos(int reservaId, [FromQuery] ConsultaPaginadaModel consulta, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await MisReservas().AnyAsync(x => x.Id == reservaId, ct))
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        var eventos = await ReservaConsultas.EventosPublicosAsync(_db, reservaId, ct);
        return Ok(ApiResponse<PaginaModel<EventoPublicoModel>>.Ok(eventos.Paginar(consulta)));
    }

    /// <summary>
    /// Autorizaciones, cobros y devoluciones simuladas de una reserva propia.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpGet("api/reservas/{reservaId:int}/pagos")]
    [ProducesResponseType<ApiResponse<List<PagoReservaModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMisPagos(int reservaId, CancellationToken ct)
    {
        if (!await MisReservas().AnyAsync(x => x.Id == reservaId, ct))
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        return Ok(ApiResponse<List<PagoReservaModel>>.Ok(await ReservaConsultas.PagosAsync(_db, reservaId, ct)));
    }

    /// <summary>
    /// Cancela una reserva propia si la política y el estado lo permiten. Libera cupos y anula o reembolsa el pago simulado.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpPost("api/reservas/{reservaId:int}/cancelacion")]
    [ProducesResponseType<ApiResponse<ReservaEstadoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelarMiReserva(int reservaId, CancelarReservaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null || reserva.ClienteId != User.ClienteId())
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            var resultado = await CancelacionReserva.CancelarAsync(_db, reserva, OrigenesEventoCodigo.Cliente, User.UsuarioId(),
                modelo.Motivo.Trim(), esPersonal: false, reembolsoTotal: false, ct);

            if (!resultado.Exito)
                return StatusCode(resultado.Status, ApiResponse.Error(resultado.Mensaje!, resultado.ErrorCode!));

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var estado = await ReservaConsultas.EstadoAsync(_db, reserva.Id, resultado.ResultadoPago, resultado.Reembolsado, ct);
            return Ok(ApiResponse<ReservaEstadoModel>.Ok(estado, "Reserva cancelada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Acepta o declina una alternativa propuesta por el agente. Aceptar vuelve a verificar cupo y aplica el cambio.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpPost("api/reservas/{reservaId:int}/alternativas/{eventoId:int}/respuesta")]
    [ProducesResponseType<ApiResponse<RespuestaAlternativaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ResponderAlternativa(int reservaId, int eventoId, ResponderAlternativaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var usuarioId = User.UsuarioId();
        var motivo = ReservaReglas.Limpiar(modelo.Motivo);

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null || reserva.ClienteId != User.ClienteId())
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            var tipoCambioId = await _db.IdCatalogoAsync<TiposEventoReserva>(TiposEventoCodigo.CambioItinerario, ct);
            var evento = await _db.EventosReservas
                .FirstOrDefaultAsync(x => x.Id == eventoId && x.ReservaId == reservaId && x.TipoEventoReservaId == tipoCambioId && !x.Eliminado, ct);

            var propuesta = DetallePropuesta.Leer(evento?.Detalle);
            if (evento is null || propuesta is null)
                return NotFound(ApiResponse.Error("Propuesta no encontrada", "PROPUESTA_NO_ENCONTRADA"));

            if (propuesta.EstadoPropuesta != DetallePropuesta.Pendiente)
                return Conflict(ApiResponse.Error("La propuesta ya se resolvió", "PROPUESTA_RESUELTA"));

            var ahora = HoraHonduras.Ahora();
            if (propuesta.VenceEn < ahora)
                return Conflict(ApiResponse.Error("La propuesta venció", "PROPUESTA_VENCIDA"));

            var estadoActual = await ReservaReglas.CodigoEstadoAsync(_db, reserva, ct);
            if (!EstadosReservaCodigo.ConCupoApartado.Contains(estadoActual))
                return Conflict(ApiResponse.Error($"Una reserva {estadoActual} no admite cambios", "ESTADO_RESERVA_INVALIDO"));

            propuesta.RespondidaEn = ahora;
            propuesta.MotivoRespuesta = motivo;

            if (modelo.Aceptada != true)
            {
                propuesta.EstadoPropuesta = DetallePropuesta.Declinada;
                evento.Detalle = propuesta.Serializar();

                await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.CambioItinerario, OrigenesEventoCodigo.Cliente, usuarioId,
                    motivo, "El cliente declinó la alternativa",
                    new { PropuestaEventoId = evento.Id, EstadoPropuesta = DetallePropuesta.Declinada, MensajeCliente = "Declinaste la alternativa propuesta." }, ct);

                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);

                return Ok(ApiResponse<RespuestaAlternativaModel>.Ok(new RespuestaAlternativaModel
                {
                    Aceptada = false,
                    Reserva = (await ReservaConsultas.DetalleAsync(_db, _db.Reservas.Where(x => x.Id == reservaId), ct))!
                }, "Alternativa declinada"));
            }

            var resultado = await Cotizador.CotizarAsync(_db, propuesta.Seleccion, reserva, verificarCupo: false, ct);
            if (!resultado.Exito)
                return StatusCode(resultado.Status, ApiResponse.Error(resultado.Mensaje!, resultado.ErrorCode!));

            var nueva = resultado.Cotizacion!;
            var usoAnterior = UsoInventario.DeReserva(reserva);
            var usoNuevo = new UsoInventario(nueva.HotelId, nueva.Entrada, nueva.Salida, nueva.Habitaciones,
                nueva.TransporteIda.SalidaId, nueva.TransporteVuelta.SalidaId, nueva.Viajeros);

            var inventario = await ReservaReglas.BloquearInventarioAsync(_db, [usoAnterior, usoNuevo], ct);
            ReservaReglas.Liberar(inventario, usoAnterior);

            var errorCupo = await ReservaReglas.ApartarAsync(_db, inventario, usoNuevo, ct);
            if (errorCupo is not null)
            {
                await transaction.RollbackAsync(ct);
                return Conflict(ApiResponse.Error(errorCupo, "CUPO_INSUFICIENTE"));
            }

            var importeAnterior = (await ReservaConsultas.ImportesAsync(_db, reserva.Id, ct)).TotalAPagar;

            reserva.ModalidadReservaId = await _db.IdCatalogoAsync<ModalidadesReserva>(nueva.Modalidad, ct);
            reserva.SalidaPaqueteId = nueva.SalidaPaqueteId;
            reserva.HotelId = nueva.HotelId;
            reserva.PlanHotelId = nueva.PlanHotelId;
            reserva.Entrada = nueva.Entrada;
            reserva.Salida = nueva.Salida;
            reserva.TransporteIdaId = nueva.TransporteIda.SalidaId;
            reserva.TransporteVueltaId = nueva.TransporteVuelta.SalidaId;
            reserva.OfertaId = nueva.OfertaId;
            reserva.PrecioBrutoPersona = nueva.PrecioBrutoPersona;
            reserva.DescuentoPersona = nueva.DescuentoPersona;

            // Los renglones fiscales se recalculan para el nuevo itinerario
            var anteriores = await _db.ImpuestosReservas.Where(x => x.ReservaId == reserva.Id && !x.Eliminado).ToListAsync(ct);
            foreach (var renglon in anteriores)
                renglon.Eliminado = true;
            AgregarImpuestos(reserva, nueva.Impuestos);

            var (resultadoPago, diferencia, errorPago) = await AjustarPagoAsync(reserva, estadoActual, nueva.TotalAPagar, ct);
            if (errorPago is not null)
            {
                await transaction.RollbackAsync(ct);
                return UnprocessableEntity(ApiResponse.Error(errorPago, "AUTORIZACION_RECHAZADA"));
            }

            propuesta.EstadoPropuesta = DetallePropuesta.Aceptada;
            evento.Detalle = propuesta.Serializar();

            var mensaje = diferencia switch
            {
                > 0 => $"Aplicamos el cambio de itinerario de tu reserva #{reserva.Id}. Ajuste cobrado: L {diferencia:N2}.",
                < 0 => $"Aplicamos el cambio de itinerario de tu reserva #{reserva.Id}. Ajuste a tu favor: L {-diferencia:N2}.",
                _ => $"Aplicamos el cambio de itinerario de tu reserva #{reserva.Id}."
            };

            await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.CambioItinerario, OrigenesEventoCodigo.Cliente, usuarioId,
                motivo, "El cliente aceptó la alternativa y se intercambió la asignación",
                new
                {
                    PropuestaEventoId = evento.Id,
                    EstadoPropuesta = DetallePropuesta.Aceptada,
                    ItinerarioAnterior = usoAnterior,
                    ItinerarioNuevo = usoNuevo,
                    ImporteAnterior = importeAnterior,
                    ImporteNuevo = nueva.TotalAPagar,
                    Diferencia = diferencia,
                    ResultadoPago = resultadoPago,
                    MensajeCliente = mensaje
                }, ct);

            ReservaReglas.AgregarAviso(_db, reserva, mensaje);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<RespuestaAlternativaModel>.Ok(new RespuestaAlternativaModel
            {
                Aceptada = true,
                Reserva = (await ReservaConsultas.DetalleAsync(_db, _db.Reservas.Where(x => x.Id == reservaId), ct))!,
                ResultadoPago = resultadoPago,
                Diferencia = diferencia
            }, "Alternativa aplicada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private IQueryable<Reserva> MisReservas()
    {
        var clienteId = User.ClienteId();
        return _db.Reservas.AsNoTracking().Where(x => x.ClienteId == clienteId && !x.Eliminado);
    }

    private void AgregarImpuestos(Reserva reserva, IEnumerable<RenglonImpuestoModel> renglones)
    {
        foreach (var renglon in renglones)
        {
            _db.ImpuestosReservas.Add(new ImpuestosReserva
            {
                Reserva = reserva,
                ImpuestoId = renglon.ImpuestoId,
                Concepto = renglon.Concepto,
                BaseImponible = renglon.BaseImponible,
                TasaPorcentaje = renglon.TasaPorcentaje,
                Importe = renglon.Importe,
                ImporteExonerado = 0,
                IncluidoEnSubtotal = renglon.IncluidoEnSubtotal
            });
        }
    }

    /// <summary>
    /// Pendiente: reemplaza la autorización por el nuevo importe. Confirmada: cobra o reembolsa la diferencia.
    /// </summary>
    private async Task<(string Resultado, decimal Diferencia, string? Error)> AjustarPagoAsync(
        Reserva reserva, string estado, decimal nuevoTotal, CancellationToken ct)
    {
        if (estado == EstadosReservaCodigo.Pendiente)
        {
            var anterior = await ReservaReglas.AutorizacionVigenteAsync(_db, reserva.Id, ct);
            var diferenciaPendiente = nuevoTotal - (anterior?.Monto ?? 0);

            await ReservaReglas.AnularAutorizacionesAsync(_db, reserva.Id, ct);
            var pago = await ReservaReglas.AutorizarPagoAsync(_db, reserva, nuevoTotal, null, ct);
            return pago is null
                ? ("", 0, "El simulador no autorizó el nuevo importe")
                : ("nueva_autorizacion", diferenciaPendiente, null);
        }

        var cobrado = (await ReservaReglas.PagosCobradosAsync(_db, reserva.Id, ct)).Sum(x => x.Monto - x.MontoReembolsado);
        var diferencia = nuevoTotal - cobrado;

        if (diferencia > 0)
        {
            var ajuste = await ReservaReglas.AutorizarPagoAsync(_db, reserva, diferencia, null, ct);
            if (ajuste is null)
                return ("", 0, "El simulador no autorizó el ajuste");

            ajuste.EstadoPagoId = await _db.IdCatalogoAsync<EstadosPago>(EstadosPagoCodigo.Cobrado, ct);
            return ("ajuste_cobrado", diferencia, null);
        }

        if (diferencia < 0)
        {
            await ReservaReglas.ReembolsarAsync(_db, reserva.Id, -diferencia, ct);
            return ("ajuste_reembolsado", diferencia, null);
        }

        return ("sin_ajuste", 0, null);
    }

    private async Task<(int ReservaId, string? Hash)?> BuscarReenvioAsync(string referenciaPago, int clienteId, CancellationToken ct)
    {
        var reservaId = await _db.Pagos.AsNoTracking()
            .Where(x => x.ReferenciaSimulada == referenciaPago && x.Reserva.ClienteId == clienteId)
            .Select(x => (int?)x.ReservaId)
            .FirstOrDefaultAsync(ct);

        if (reservaId is null)
            return null;

        var solicitudId = await _db.IdCatalogoAsync<TiposEventoReserva>(TiposEventoCodigo.Solicitud, ct);
        var detalles = await _db.EventosReservas.AsNoTracking()
            .Where(x => x.ReservaId == reservaId && x.TipoEventoReservaId == solicitudId)
            .OrderBy(x => x.Id)
            .Select(x => x.Detalle)
            .ToListAsync(ct);

        foreach (var detalle in detalles)
        {
            using var doc = JsonDocument.Parse(detalle);
            if (doc.RootElement.TryGetProperty("HashSeleccion", out var hash))
                return (reservaId.Value, hash.GetString());
        }

        return (reservaId.Value, null);
    }

    private static long ClaveBloqueo(string texto) =>
        BitConverter.ToInt64(SHA256.HashData(Encoding.UTF8.GetBytes(texto)), 0);
}
