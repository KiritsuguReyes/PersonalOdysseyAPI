using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Transporte.Salidas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Transporte.Salidas;

[ApiController]
public class SalidasTransporteController : ControllerBase
{
    /// <summary>Transiciones permitidas por código de estado. Cancelada y realizada son finales.</summary>
    private static readonly Dictionary<string, string[]> Transiciones = new()
    {
        [EstadosSalidaCodigo.Programada] = [EstadosSalidaCodigo.Suspendida, EstadosSalidaCodigo.Cancelada, EstadosSalidaCodigo.Realizada],
        [EstadosSalidaCodigo.Suspendida] = [EstadosSalidaCodigo.Programada, EstadosSalidaCodigo.Cancelada],
        [EstadosSalidaCodigo.Cancelada] = [],
        [EstadosSalidaCodigo.Realizada] = []
    };

    private readonly PersonalOdysseyEntities _db;

    public SalidasTransporteController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista horarios por ruta, fecha, estado y ocupación.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/transporte/salidas")]
    [ProducesResponseType<ApiResponse<PaginaModel<SalidaTransporteModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarSalidasTransporte([FromQuery] ListarSalidasTransporteModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.SalidasTransportes.AsNoTracking().Where(x => !x.Eliminado);

        if (filtro.ServicioId is not null)
            query = query.Where(x => x.ServicioId == filtro.ServicioId);

        if (filtro.Desde is not null)
        {
            var desde = HoraHonduras.Normalizar(filtro.Desde.Value).Date;
            query = query.Where(x => x.SaleEn >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var limite = HoraHonduras.Normalizar(filtro.Hasta.Value).Date.AddDays(1);
            query = query.Where(x => x.SaleEn < limite);
        }

        var estado = ReservaReglas.Limpiar(filtro.Estado)?.ToLowerInvariant();
        if (estado is not null)
            query = query.Where(x => x.EstadoSalidaTransporte.Codigo == estado);

        var pagina = await Proyectar(query.OrderBy(x => x.SaleEn).ThenBy(x => x.Id)).PaginarAsync(filtro, ct);
        return Ok(ApiResponse<PaginaModel<SalidaTransporteModel>>.Ok(pagina));
    }

    /// <summary>
    /// Agrega un viaje concreto con tarifa, cupo y horario local. Queda Programada.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/transporte/salidas")]
    [ProducesResponseType<ApiResponse<SalidaTransporteModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearSalidaTransporte(CrearSalidaTransporteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var saleEn = HoraHonduras.Normalizar(modelo.SaleEn!.Value);
        var llegaEn = HoraHonduras.Normalizar(modelo.LlegaEn!.Value);

        var servicio = await _db.ServiciosTransportes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == modelo.ServicioId && !x.Eliminado, ct);
        if (servicio is null)
            return UnprocessableEntity(ApiResponse.Error("El servicio de transporte no existe", "SERVICIO_NO_ENCONTRADO"));

        if (!servicio.Activo)
            return UnprocessableEntity(ApiResponse.Error("El servicio de transporte está inactivo", "SERVICIO_INACTIVO"));

        var errorHorario = ValidarHorario(saleEn, llegaEn);
        if (errorHorario is not null)
            return errorHorario;

        if (await _db.SalidasTransportes.AnyAsync(x => x.ServicioId == modelo.ServicioId && x.SaleEn == saleEn, ct))
            return Conflict(ApiResponse.Error("Ya existe una salida para esa ruta y hora", "SALIDA_DUPLICADA"));

        var salida = new SalidasTransporte
        {
            ServicioId = modelo.ServicioId,
            SaleEn = saleEn,
            LlegaEn = llegaEn,
            TarifaPersona = modelo.TarifaPersona,
            CupoAgencia = modelo.CupoAgencia,
            AsientosOcupados = 0,
            EstadoSalidaTransporteId = await _db.IdCatalogoAsync<EstadosSalidaTransporte>(EstadosSalidaCodigo.Programada, ct)
        };

        _db.SalidasTransportes.Add(salida);
        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.SalidasTransportes.AsNoTracking().Where(x => x.Id == salida.Id)).FirstAsync(ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<SalidaTransporteModel>.Ok(detalle));
    }

    /// <summary>
    /// Ajusta tarifa, cupo u horario. Tarifa y horario solo cambian sin reservas activas; con reservas se usa contingencia.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/transporte/salidas/{salidaId:int}")]
    [ProducesResponseType<ApiResponse<SalidaTransporteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarSalidaTransporte(int salidaId, ActualizarSalidaTransporteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var salida = await BloquearSalidaAsync(salidaId, ct);
            if (salida is null)
                return NotFound(ApiResponse.Error("Salida de transporte no encontrada", "SALIDA_NO_ENCONTRADA"));

            var estado = await CodigoEstadoAsync(salida.EstadoSalidaTransporteId, ct);
            if (estado is EstadosSalidaCodigo.Cancelada or EstadosSalidaCodigo.Realizada)
                return Conflict(ApiResponse.Error("Una salida cancelada o realizada ya no se puede editar", "SALIDA_NO_EDITABLE"));

            var saleEn = modelo.SaleEn is null ? salida.SaleEn : HoraHonduras.Normalizar(modelo.SaleEn.Value);
            var llegaEn = modelo.LlegaEn is null ? salida.LlegaEn : HoraHonduras.Normalizar(modelo.LlegaEn.Value);
            var tarifa = modelo.TarifaPersona ?? salida.TarifaPersona;
            var cupo = modelo.CupoAgencia ?? salida.CupoAgencia;

            var cambiaHorario = saleEn != salida.SaleEn || llegaEn != salida.LlegaEn;
            var cambiaTarifa = tarifa != salida.TarifaPersona;

            if (cambiaHorario)
            {
                var errorHorario = ValidarHorario(saleEn, llegaEn);
                if (errorHorario is not null)
                    return errorHorario;
            }

            if ((cambiaHorario || cambiaTarifa) && await TieneReservasActivasAsync(salida.Id, ct))
                return Conflict(ApiResponse.Error(
                    "La salida tiene reservas pendientes o confirmadas; registrá el cambio como contingencia", "SALIDA_COMPROMETIDA"));

            if (cupo < salida.AsientosOcupados)
                return Conflict(ApiResponse.Error(
                    $"La salida tiene {salida.AsientosOcupados} asientos ocupados; el cupo no puede ser menor", "CUPO_MENOR_A_OCUPADO"));

            if (saleEn != salida.SaleEn
                && await _db.SalidasTransportes.AnyAsync(x => x.Id != salida.Id && x.ServicioId == salida.ServicioId && x.SaleEn == saleEn, ct))
                return Conflict(ApiResponse.Error("Ya existe una salida para esa ruta y hora", "SALIDA_DUPLICADA"));

            salida.SaleEn = saleEn;
            salida.LlegaEn = llegaEn;
            salida.TarifaPersona = tarifa;
            salida.CupoAgencia = cupo;

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var detalle = await Proyectar(_db.SalidasTransportes.AsNoTracking().Where(x => x.Id == salida.Id)).FirstAsync(ct);
            return Ok(ApiResponse<SalidaTransporteModel>.Ok(detalle));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Identifica las fechas de paquetes y las reservas pendientes o confirmadas que dependen de ese tramo.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpGet("api/admin/transporte/salidas/{salidaId:int}/impacto")]
    [ProducesResponseType<ApiResponse<ImpactoTransporteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarImpactoTransporte(int salidaId, CancellationToken ct)
    {
        var impacto = await ConsultarImpactoAsync(salidaId, ct);
        if (impacto is null)
            return NotFound(ApiResponse.Error("Salida de transporte no encontrada", "SALIDA_NO_ENCONTRADA"));

        return Ok(ApiResponse<ImpactoTransporteModel>.Ok(impacto));
    }

    /// <summary>
    /// Suspende, cancela, realiza o vuelve a programar una salida. Registra incidentes y avisos en las reservas afectadas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/transporte/salidas/{salidaId:int}/estado")]
    [ProducesResponseType<ApiResponse<CambioEstadoSalidaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CambiarEstadoSalida(int salidaId, CambiarEstadoSalidaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var estadoNuevo = await _db.EstadosSalidaTransportes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == modelo.EstadoId && !x.Eliminado, ct);
        if (estadoNuevo is null)
            return UnprocessableEntity(ApiResponse.Error("El estado no existe", "ESTADO_INVALIDO"));

        var motivo = ReservaReglas.Limpiar(modelo.Motivo);
        var esIncidencia = estadoNuevo.Codigo is EstadosSalidaCodigo.Suspendida or EstadosSalidaCodigo.Cancelada;
        if (esIncidencia && motivo is null)
            return UnprocessableEntity(ApiResponse.Error("Indicá el motivo de la suspensión o cancelación", "MOTIVO_REQUERIDO"));

        var existe = await _db.SalidasTransportes.AnyAsync(x => x.Id == salidaId && !x.Eliminado, ct);
        if (!existe)
            return NotFound(ApiResponse.Error("Salida de transporte no encontrada", "SALIDA_NO_ENCONTRADA"));

        var usuarioId = User.UsuarioId();
        var notificadas = 0;
        string estadoAnterior;

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Orden de bloqueo estable: primero las reservas afectadas (por id) y después la salida
            var idsPrevios = await ReservasActivasQuery(salidaId, ct).Select(x => x.Id).ToListAsync(ct);
            var reservas = new Dictionary<int, Reserva>();
            foreach (var id in idsPrevios.Order())
            {
                var bloqueada = await ReservaReglas.BloquearReservaAsync(_db, id, ct);
                if (bloqueada is not null)
                    reservas[id] = bloqueada;
            }

            var salida = await BloquearSalidaAsync(salidaId, ct);
            if (salida is null)
                return NotFound(ApiResponse.Error("Salida de transporte no encontrada", "SALIDA_NO_ENCONTRADA"));

            estadoAnterior = await CodigoEstadoAsync(salida.EstadoSalidaTransporteId, ct);
            if (!Transiciones.TryGetValue(estadoAnterior, out var permitidos) || !permitidos.Contains(estadoNuevo.Codigo))
                return Conflict(ApiResponse.Error(
                    $"No se puede pasar de {estadoAnterior} a {estadoNuevo.Codigo}", "TRANSICION_INVALIDA"));

            if (estadoNuevo.Codigo == EstadosSalidaCodigo.Realizada && salida.SaleEn > HoraHonduras.Ahora())
                return Conflict(ApiResponse.Error("La salida todavía no ha partido", "TRANSICION_INVALIDA"));

            salida.EstadoSalidaTransporteId = estadoNuevo.Id;

            // Las reservas activas sobre la salida reciben incidente y aviso, salvo al marcarla realizada
            if (estadoNuevo.Codigo != EstadosSalidaCodigo.Realizada)
            {
                var activas = await ReservasActivasQuery(salidaId, ct).Select(x => x.Id).ToListAsync(ct);
                foreach (var id in activas)
                {
                    if (!reservas.ContainsKey(id))
                    {
                        var reserva = await _db.Reservas.FirstOrDefaultAsync(x => x.Id == id && !x.Eliminado, ct);
                        if (reserva is not null)
                            reservas[id] = reserva;
                    }
                }

                var confirmadaId = await _db.IdCatalogoAsync<EstadosReserva>(EstadosReservaCodigo.Confirmada, ct);
                var pendienteId = await _db.IdCatalogoAsync<EstadosReserva>(EstadosReservaCodigo.Pendiente, ct);

                foreach (var reserva in reservas.Values.Where(x => activas.Contains(x.Id)
                                                                    && (x.EstadoReservaId == pendienteId || x.EstadoReservaId == confirmadaId)))
                {
                    var tramo = reserva.TransporteIdaId == salida.Id ? "ida" : "vuelta";
                    var mensaje = MensajeCliente(estadoNuevo.Codigo, tramo, salida.SaleEn, reserva.Id);

                    await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Incidente, OrigenesEventoCodigo.Empleado,
                        usuarioId, motivo ?? $"La salida de transporte volvió a {estadoNuevo.Nombre.ToLowerInvariant()}", null,
                        new
                        {
                            Servicio = "transporte_" + tramo,
                            SalidaTransporteId = salida.Id,
                            EstadoSalidaAnterior = estadoAnterior,
                            EstadoSalidaNuevo = estadoNuevo.Codigo,
                            MensajeCliente = mensaje
                        }, ct);

                    ReservaReglas.AgregarAviso(_db, reserva, mensaje);
                    notificadas++;
                }
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        var impacto = await ConsultarImpactoAsync(salidaId, ct);
        return Ok(ApiResponse<CambioEstadoSalidaModel>.Ok(new CambioEstadoSalidaModel
        {
            SalidaId = salidaId,
            EstadoAnteriorCodigo = estadoAnterior,
            EstadoId = estadoNuevo.Id,
            EstadoCodigo = estadoNuevo.Codigo,
            Estado = estadoNuevo.Nombre,
            ReservasNotificadas = notificadas,
            Impacto = impacto!
        }));
    }

    private async Task<ImpactoTransporteModel?> ConsultarImpactoAsync(int salidaId, CancellationToken ct)
    {
        var salida = await Proyectar(_db.SalidasTransportes.AsNoTracking().Where(x => x.Id == salidaId && !x.Eliminado))
            .FirstOrDefaultAsync(ct);
        if (salida is null)
            return null;

        var salidasPaquete = await _db.SalidasPaquetes.AsNoTracking()
            .Where(x => !x.Eliminado && (x.TransporteIdaId == salidaId || x.TransporteVueltaId == salidaId))
            .OrderBy(x => x.Entrada).ThenBy(x => x.Id)
            .Select(x => new SalidaPaqueteAfectadaModel
            {
                SalidaPaqueteId = x.Id,
                PaqueteId = x.PaqueteId,
                PaqueteNombre = x.Paquete.Nombre,
                Entrada = x.Entrada,
                Salida = x.Salida,
                Publicada = x.Publicada,
                Uso = x.TransporteIdaId == salidaId ? "ida" : "vuelta"
            })
            .ToListAsync(ct);

        var opciones = await _db.OpcionesPaquetes.AsNoTracking()
            .Where(x => !x.Eliminado && x.SalidaTransporteId == salidaId)
            .OrderBy(x => x.SalidaPaqueteId).ThenBy(x => x.Id)
            .Select(x => new OpcionAfectadaModel
            {
                OpcionId = x.Id,
                SalidaPaqueteId = x.SalidaPaqueteId,
                PaqueteNombre = x.SalidaPaquete.Paquete.Nombre,
                TipoCodigo = x.TipoOpcionPaquete.Codigo,
                Activa = x.Activa
            })
            .ToListAsync(ct);

        var reservas = await ReservasActivasQuery(salidaId, ct)
            .OrderBy(x => x.VenceEn).ThenBy(x => x.Id)
            .Select(x => new
            {
                EstadoCodigo = x.EstadoReserva.Codigo,
                Estado = x.EstadoReserva.Nombre,
                Item = new ReservaAfectadaModel
                {
                    ReservaId = x.Id,
                    ClienteId = x.ClienteId,
                    ClienteNombre = x.Cliente.Nombre,
                    Entrada = x.Entrada,
                    Salida = x.Salida,
                    Viajeros = x.Viajeros,
                    VenceEn = x.VenceEn,
                    Uso = x.TransporteIdaId == salidaId ? "ida" : "vuelta"
                }
            })
            .ToListAsync(ct);

        var grupos = reservas
            .GroupBy(x => new { x.EstadoCodigo, x.Estado })
            .Select(g => new GrupoReservasAfectadasModel
            {
                EstadoCodigo = g.Key.EstadoCodigo,
                Estado = g.Key.Estado,
                Cantidad = g.Count(),
                Viajeros = g.Sum(x => x.Item.Viajeros),
                Items = g.Select(x => x.Item).ToList()
            })
            .OrderBy(x => x.EstadoCodigo)
            .ToList();

        return new ImpactoTransporteModel
        {
            Salida = salida,
            SalidasPaquete = salidasPaquete,
            Opciones = opciones,
            Reservas = grupos,
            TotalReservas = reservas.Count,
            TotalViajeros = reservas.Sum(x => x.Item.Viajeros)
        };
    }

    private IQueryable<Reserva> ReservasActivasQuery(int salidaId, CancellationToken ct) =>
        _db.Reservas.AsNoTracking()
            .Where(x => !x.Eliminado
                        && (x.TransporteIdaId == salidaId || x.TransporteVueltaId == salidaId)
                        && EstadosReservaCodigo.ConCupoApartado.Contains(x.EstadoReserva.Codigo));

    private Task<bool> TieneReservasActivasAsync(int salidaId, CancellationToken ct) =>
        ReservasActivasQuery(salidaId, ct).AnyAsync(ct);

    private async Task<SalidasTransporte?> BloquearSalidaAsync(int salidaId, CancellationToken ct)
    {
        var filas = await _db.SalidasTransportes.FromSql(
            $"""
            SELECT * FROM personal_odyssey_catalogo.salidas_transporte
            WHERE id = {salidaId} FOR UPDATE
            """).ToListAsync(ct);

        return filas.SingleOrDefault(x => !x.Eliminado);
    }

    private Task<string> CodigoEstadoAsync(int estadoId, CancellationToken ct) =>
        _db.EstadosSalidaTransportes.AsNoTracking().Where(x => x.Id == estadoId).Select(x => x.Codigo).FirstAsync(ct);

    private IActionResult? ValidarHorario(DateTime saleEn, DateTime llegaEn)
    {
        if (llegaEn <= saleEn)
            return UnprocessableEntity(ApiResponse.Error("La llegada debe ser posterior a la partida", "HORARIO_INVALIDO"));

        if (saleEn <= HoraHonduras.Ahora())
            return UnprocessableEntity(ApiResponse.Error("La partida debe ser futura", "HORARIO_INVALIDO"));

        return null;
    }

    private static string MensajeCliente(string estadoCodigo, string tramo, DateTime saleEn, int reservaId) => estadoCodigo switch
    {
        EstadosSalidaCodigo.Suspendida =>
            $"El transporte de {tramo} del {saleEn:dd/MM/yyyy HH:mm} de tu reserva #{reservaId} fue suspendido. Te contactaremos con una alternativa.",
        EstadosSalidaCodigo.Cancelada =>
            $"El transporte de {tramo} del {saleEn:dd/MM/yyyy HH:mm} de tu reserva #{reservaId} fue cancelado. Te contactaremos con una alternativa.",
        _ =>
            $"El transporte de {tramo} del {saleEn:dd/MM/yyyy HH:mm} de tu reserva #{reservaId} vuelve a estar programado."
    };

    private static IQueryable<SalidaTransporteModel> Proyectar(IQueryable<SalidasTransporte> query) =>
        query.Select(x => new SalidaTransporteModel
        {
            SalidaId = x.Id,
            ServicioId = x.ServicioId,
            Operador = x.Servicio.Operador,
            Origen = x.Servicio.Origen.Nombre,
            Destino = x.Servicio.Destino.Nombre,
            Medio = x.Servicio.MedioTransporte.Nombre,
            SaleEn = x.SaleEn,
            LlegaEn = x.LlegaEn,
            TarifaPersona = x.TarifaPersona,
            CupoAgencia = x.CupoAgencia,
            AsientosOcupados = x.AsientosOcupados,
            AsientosRestantes = x.CupoAgencia - x.AsientosOcupados,
            EstadoId = x.EstadoSalidaTransporteId,
            EstadoCodigo = x.EstadoSalidaTransporte.Codigo,
            Estado = x.EstadoSalidaTransporte.Nombre
        });
}
