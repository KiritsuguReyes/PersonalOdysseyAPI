using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.GestionReservas.Models;
using PersonalOdysseyAPI.Controllers.Reservas;
using PersonalOdysseyAPI.Controllers.Reservas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.GestionReservas;

/// <summary>
/// Bandeja de trabajo del agente: consultas de reservas, historial interno y pagos.
/// </summary>
[ApiController]
public class GestionReservasController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public GestionReservasController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Solicitudes y viajes para revisión. Las pendientes se ordenan por vencimiento.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpGet("api/gestion/reservas")]
    [ProducesResponseType<ApiResponse<PaginaModel<ReservaBandejaModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarReservasGestion([FromQuery] FiltroGestionReservasModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var ahora = HoraHonduras.Ahora();
        var reservas = _db.Reservas.AsNoTracking().Where(x => !x.Eliminado);

        var estado = ReservaReglas.Limpiar(filtro.Estado)?.ToLowerInvariant();
        if (estado is not null)
            reservas = reservas.Where(x => x.EstadoReserva.Codigo == estado);

        if (filtro.ClienteId is not null)
            reservas = reservas.Where(x => x.ClienteId == filtro.ClienteId);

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

        if (filtro.VenceAntesDe is not null)
        {
            var limite = HoraHonduras.Normalizar(filtro.VenceAntesDe.Value);
            reservas = reservas.Where(x => x.VenceEn < limite);
        }

        var pagina = await (
                from r in reservas
                join i in _db.ResumenImportesReservas on (int?)r.Id equals i.ReservaId into importes
                from i in importes.DefaultIfEmpty()
                let pendiente = r.EstadoReserva.Codigo == EstadosReservaCodigo.Pendiente
                orderby pendiente descending, (pendiente ? r.VenceEn : r.Entrada), r.Id
                select new ReservaBandejaModel
                {
                    ReservaId = r.Id,
                    Estado = r.EstadoReserva.Codigo,
                    EstadoNombre = r.EstadoReserva.Nombre,
                    Modalidad = r.ModalidadReserva.Codigo,
                    ClienteId = r.ClienteId,
                    Cliente = r.Cliente.Nombre,
                    Paquete = r.SalidaPaquete != null ? r.SalidaPaquete.Paquete.Nombre : null,
                    Destino = r.Hotel.Destino.Nombre,
                    Hotel = r.Hotel.Nombre,
                    Entrada = r.Entrada,
                    Salida = r.Salida,
                    Viajeros = r.Viajeros,
                    TotalAPagar = i != null ? i.TotalAPagar ?? 0 : 0,
                    VenceEn = r.VenceEn,
                    FechaSolicitud = r.FechaCreacion,
                    HotelConfirmado = r.HotelConfirmadoEn != null,
                    TransporteConfirmado = r.TransporteConfirmadoEn != null,
                    PlazoVencido = pendiente && r.VenceEn < ahora,
                    TransporteAfectado = r.TransporteIda.EstadoSalidaTransporte.Codigo != EstadosSalidaCodigo.Programada
                                         || r.TransporteVuelta.EstadoSalidaTransporte.Codigo != EstadosSalidaCodigo.Programada,
                    TieneRtn = r.RtnComprador != null
                })
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<ReservaBandejaModel>>.Ok(pagina));
    }

    /// <summary>
    /// Ficha operativa: itinerario, RTN, importes, respaldo fiscal, confirmaciones y resumen del pago.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpGet("api/gestion/reservas/{reservaId:int}")]
    [ProducesResponseType<ApiResponse<ReservaGestionModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerReservaGestion(int reservaId, CancellationToken ct)
    {
        var reservas = _db.Reservas.Where(x => x.Id == reservaId && !x.Eliminado);
        var detalle = await ReservaConsultas.DetalleAsync(_db, reservas, ct);
        if (detalle is null)
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        var datos = await reservas.AsNoTracking()
            .Select(x => new
            {
                x.RtnComprador,
                x.HotelConfirmadoEn,
                x.TransporteConfirmadoEn,
                Agente = x.Agente != null ? x.Agente.Nombre : null,
                Cliente = new ClienteReservaModel
                {
                    ClienteId = x.ClienteId,
                    Nombre = x.Cliente.Nombre,
                    Correo = x.Cliente.Usuario.Correo,
                    Telefono = x.Cliente.Telefono,
                    Categoria = x.Cliente.CategoriaCliente.Nombre
                }
            })
            .FirstAsync(ct);

        var pagos = await ReservaConsultas.PagosAsync(_db, reservaId, ct);

        return Ok(ApiResponse<ReservaGestionModel>.Ok(new ReservaGestionModel
        {
            Reserva = detalle,
            Cliente = datos.Cliente,
            RtnComprador = datos.RtnComprador,
            RespaldoFiscal = await RespaldoFiscalAsync(reservaId, ct),
            HotelConfirmadoEn = datos.HotelConfirmadoEn,
            TransporteConfirmadoEn = datos.TransporteConfirmadoEn,
            Agente = datos.Agente,
            Pago = new ResumenPagoModel
            {
                Autorizado = pagos.Where(x => x.Estado == EstadosPagoCodigo.Autorizado).Sum(x => x.Monto),
                Cobrado = pagos.Where(x => x.Estado is EstadosPagoCodigo.Cobrado or EstadosPagoCodigo.Reembolsado).Sum(x => x.Monto),
                Reembolsado = pagos.Sum(x => x.MontoReembolsado),
                UltimoEstado = pagos.LastOrDefault()?.Estado,
                AutorizacionVigente = pagos.Any(x => x.Estado == EstadosPagoCodigo.Autorizado)
            }
        }));
    }

    /// <summary>
    /// Historial interno completo con responsable y detalle.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpGet("api/gestion/reservas/{reservaId:int}/eventos")]
    [ProducesResponseType<ApiResponse<PaginaModel<EventoGestionModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarEventosGestion(int reservaId, [FromQuery] ConsultaPaginadaModel consulta, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await _db.Reservas.AnyAsync(x => x.Id == reservaId && !x.Eliminado, ct))
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        var pagina = await _db.EventosReservas.AsNoTracking()
            .Where(x => x.ReservaId == reservaId && !x.Eliminado)
            .OrderBy(x => x.FechaCreacion).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.FechaCreacion,
                Tipo = x.TipoEventoReserva.Codigo,
                TipoNombre = x.TipoEventoReserva.Nombre,
                Origen = x.OrigenEventoReserva.Codigo,
                x.AutorUsuarioId,
                Responsable = x.AutorUsuario == null ? null
                    : x.AutorUsuario.EmpleadoUsuario != null ? x.AutorUsuario.EmpleadoUsuario.Nombre
                    : x.AutorUsuario.ClienteUsuario != null ? x.AutorUsuario.ClienteUsuario.Nombre
                    : x.AutorUsuario.Correo,
                x.Motivo,
                x.AccionTomada,
                x.Detalle
            })
            .PaginarAsync(consulta, ct);

        return Ok(ApiResponse<PaginaModel<EventoGestionModel>>.Ok(new PaginaModel<EventoGestionModel>
        {
            Pagina = pagina.Pagina,
            Tamano = pagina.Tamano,
            Total = pagina.Total,
            Items = pagina.Items.Select(x => new EventoGestionModel
            {
                EventoId = x.Id,
                Fecha = x.FechaCreacion,
                Tipo = x.Tipo,
                TipoNombre = x.TipoNombre,
                Origen = x.Origen,
                AutorUsuarioId = x.AutorUsuarioId,
                Responsable = x.Responsable,
                Motivo = x.Motivo,
                AccionTomada = x.AccionTomada,
                Detalle = LeerJson(x.Detalle)
            }).ToList()
        }));
    }

    /// <summary>
    /// Intentos, referencias simuladas y devoluciones para conciliar el viaje.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpGet("api/gestion/reservas/{reservaId:int}/pagos")]
    [ProducesResponseType<ApiResponse<List<PagoReservaModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPagosGestion(int reservaId, CancellationToken ct)
    {
        if (!await _db.Reservas.AnyAsync(x => x.Id == reservaId && !x.Eliminado, ct))
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        return Ok(ApiResponse<List<PagoReservaModel>>.Ok(await ReservaConsultas.PagosAsync(_db, reservaId, ct)));
    }

    /// <summary>
    /// Último respaldo fiscal que el cliente adjuntó en la solicitud (evento interno).
    /// </summary>
    private async Task<JsonElement?> RespaldoFiscalAsync(int reservaId, CancellationToken ct)
    {
        var solicitudId = await _db.IdCatalogoAsync<TiposEventoReserva>(TiposEventoCodigo.Solicitud, ct);
        var detalles = await _db.EventosReservas.AsNoTracking()
            .Where(x => x.ReservaId == reservaId && x.TipoEventoReservaId == solicitudId && !x.Eliminado)
            .OrderByDescending(x => x.Id)
            .Select(x => x.Detalle)
            .ToListAsync(ct);

        foreach (var detalle in detalles)
        {
            var json = LeerJson(detalle);
            if (json is { ValueKind: JsonValueKind.Object } objeto && objeto.TryGetProperty("RespaldoFiscal", out var respaldo))
                return respaldo.Clone();
        }

        return null;
    }

    private static JsonElement? LeerJson(string? detalle)
    {
        if (string.IsNullOrWhiteSpace(detalle))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(detalle);
            return doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
