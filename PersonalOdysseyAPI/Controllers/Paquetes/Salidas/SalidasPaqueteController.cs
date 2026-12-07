using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Paquetes.Salidas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Paquetes.Salidas;

[ApiController]
public class SalidasPaqueteController : ControllerBase
{
    private const int MaximoDiasLote = 366;

    private readonly PersonalOdysseyEntities _db;

    public SalidasPaqueteController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista fechas publicadas y borradores con sus servicios y estado de disponibilidad.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/paquetes/{paqueteId:int}/salidas")]
    [ProducesResponseType<ApiResponse<PaginaModel<SalidaPaqueteAdminModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarSalidasPaqueteAdmin(int paqueteId, [FromQuery] FiltroSalidasPaqueteAdminModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await PaqueteExisteAsync(paqueteId, ct))
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        var query = _db.SalidasPaquetes.AsNoTracking().Where(x => x.PaqueteId == paqueteId && !x.Eliminado);

        if (filtro.Desde is not null)
        {
            var desde = HoraHonduras.Normalizar(filtro.Desde.Value).Date;
            query = query.Where(x => x.Entrada >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var hasta = HoraHonduras.Normalizar(filtro.Hasta.Value).Date;
            query = query.Where(x => x.Entrada <= hasta);
        }

        if (filtro.Publicada is not null)
            query = query.Where(x => x.Publicada == filtro.Publicada);

        var pagina = await Proyectar(query.OrderBy(x => x.Entrada).ThenBy(x => x.Id)).PaginarAsync(filtro, ct);
        return Ok(ApiResponse<PaginaModel<SalidaPaqueteAdminModel>>.Ok(pagina));
    }

    /// <summary>
    /// Crea la fecha concreta con un plan de hotel y dos horarios de transporte compatibles. Queda en borrador.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/paquetes/{paqueteId:int}/salidas")]
    [ProducesResponseType<ApiResponse<SalidaPaqueteAdminModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearSalidaPaquete(int paqueteId, CrearSalidaPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var paquete = await _db.Paquetes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == paqueteId && !x.Eliminado, ct);
        if (paquete is null)
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        var entrada = HoraHonduras.Normalizar(modelo.Entrada!.Value).Date;
        var salida = HoraHonduras.Normalizar(modelo.Salida!.Value).Date;

        if (entrada < HoraHonduras.Hoy())
            return UnprocessableEntity(ApiResponse.Error("La fecha de entrada ya pasó", "FECHAS_INVALIDAS"));

        var error = await ValidarCompatibilidadAsync(paquete.DestinoId, modelo.PlanHotelId!.Value, modelo.IdaId!.Value,
            modelo.VueltaId!.Value, entrada, salida, ct);
        if (error is not null)
            return UnprocessableEntity(ApiResponse.Error(error, "SALIDA_INCOMPATIBLE"));

        var salidaPaquete = new SalidasPaquete
        {
            PaqueteId = paqueteId,
            Entrada = entrada,
            Salida = salida,
            PlanHotelId = modelo.PlanHotelId.Value,
            TransporteIdaId = modelo.IdaId.Value,
            TransporteVueltaId = modelo.VueltaId.Value,
            PrecioBasePersona = modelo.PrecioBasePersona!.Value,
            Publicada = false
        };

        _db.SalidasPaquetes.Add(salidaPaquete);
        await _db.SaveChangesAsync(ct);

        var detalle = await ConsultarAsync(salidaPaquete.Id, ct);
        return Created($"/api/admin/paquetes/{paqueteId}/salidas", ApiResponse<SalidaPaqueteAdminModel>.Ok(detalle!));
    }

    /// <summary>
    /// Previsualiza o genera fechas semanales en un rango. Cruza los tramos concretos y el hotel antes de crear cada fila.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/paquetes/{paqueteId:int}/salidas/lote")]
    [ProducesResponseType<ApiResponse<ResultadoLoteSalidasModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GenerarSalidasPaquete(int paqueteId, GenerarSalidasPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var paquete = await _db.Paquetes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == paqueteId && !x.Eliminado, ct);
        if (paquete is null)
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        var desde = HoraHonduras.Normalizar(modelo.Desde!.Value).Date;
        var hasta = HoraHonduras.Normalizar(modelo.Hasta!.Value).Date;

        if (hasta < desde || (hasta - desde).TotalDays > MaximoDiasLote)
            return UnprocessableEntity(ApiResponse.Error($"El rango debe ser finito y de máximo {MaximoDiasLote} días", "RANGO_INVALIDO"));

        if (modelo.DiasIso.Any(x => x is < 1 or > 7))
            return UnprocessableEntity(ApiResponse.Error("DiasIso admite valores de 1 (lunes) a 7 (domingo)", "DIAS_INVALIDOS"));

        if (desde < HoraHonduras.Hoy())
            desde = HoraHonduras.Hoy();

        var plan = await _db.PlanesHotels.AsNoTracking()
            .Include(x => x.Hotel)
            .FirstOrDefaultAsync(x => x.Id == modelo.PlanHotelId && !x.Eliminado, ct);
        if (plan is null || !plan.Activo || !plan.Hotel.Activo || plan.Hotel.Eliminado)
            return UnprocessableEntity(ApiResponse.Error("El plan de hotel no existe o está inactivo", "PLAN_NO_DISPONIBLE"));

        var servicios = await _db.ServiciosTransportes.AsNoTracking()
            .Where(x => (x.Id == modelo.ServicioIdaId || x.Id == modelo.ServicioVueltaId) && !x.Eliminado)
            .ToListAsync(ct);
        var servicioIda = servicios.FirstOrDefault(x => x.Id == modelo.ServicioIdaId);
        var servicioVuelta = servicios.FirstOrDefault(x => x.Id == modelo.ServicioVueltaId);

        if (servicioIda is null || servicioVuelta is null || !servicioIda.Activo || !servicioVuelta.Activo)
            return UnprocessableEntity(ApiResponse.Error("Los servicios de transporte no existen o están inactivos", "SERVICIO_NO_DISPONIBLE"));

        var destinoHotel = plan.Hotel.DestinoId;
        if (destinoHotel != paquete.DestinoId)
            return UnprocessableEntity(ApiResponse.Error("El hotel no está en el destino del paquete", "SALIDA_INCOMPATIBLE"));

        if (servicioIda.DestinoId != destinoHotel || servicioVuelta.OrigenId != destinoHotel || servicioIda.OrigenId != servicioVuelta.DestinoId)
            return UnprocessableEntity(ApiResponse.Error("Las rutas de ida y vuelta no conectan con el destino del hotel", "SALIDA_INCOMPATIBLE"));

        var programadaId = await _db.IdCatalogoAsync<EstadosSalidaTransporte>(EstadosSalidaCodigo.Programada, ct);
        var ultimaSalida = hasta.AddDays(modelo.Noches);

        // Carga en bloque de los datos del rango
        var idas = await _db.SalidasTransportes.AsNoTracking()
            .Where(x => x.ServicioId == servicioIda.Id && !x.Eliminado && x.SaleEn >= desde && x.SaleEn < hasta.AddDays(1))
            .ToListAsync(ct);
        var vueltas = await _db.SalidasTransportes.AsNoTracking()
            .Where(x => x.ServicioId == servicioVuelta.Id && !x.Eliminado && x.SaleEn >= desde && x.SaleEn < ultimaSalida.AddDays(1))
            .ToListAsync(ct);
        var noches = await _db.DisponibilidadHotels.AsNoTracking()
            .Where(x => x.HotelId == plan.HotelId && !x.Eliminado && x.Noche >= desde && x.Noche < ultimaSalida)
            .ToListAsync(ct);
        var existentes = await _db.SalidasPaquetes.AsNoTracking()
            .Where(x => x.PaqueteId == paqueteId && !x.Eliminado && x.Entrada >= desde && x.Entrada <= hasta)
            .ToListAsync(ct);

        var ahora = HoraHonduras.Ahora();
        var resultado = new ResultadoLoteSalidasModel { SoloVistaPrevia = modelo.SoloVistaPrevia };
        var nuevas = new List<(SalidasPaquete Salida, FechaLoteModel Fecha)>();

        for (var fecha = desde; fecha <= hasta; fecha = fecha.AddDays(1))
        {
            if (!modelo.DiasIso.Contains(DiaIso(fecha)))
                continue;

            var salidaHotel = fecha.AddDays(modelo.Noches);
            var item = new FechaLoteModel { Entrada = fecha, Salida = salidaHotel };
            resultado.Fechas.Add(item);

            var ida = idas.FirstOrDefault(x => x.SaleEn == fecha + modelo.HoraIda!.Value.ToTimeSpan());
            var vuelta = vueltas.FirstOrDefault(x => x.SaleEn == salidaHotel + modelo.HoraVuelta!.Value.ToTimeSpan());
            item.IdaId = ida?.Id;
            item.VueltaId = vuelta?.Id;

            var motivo = MotivoOmision(ida, vuelta, programadaId, ahora, plan, noches, fecha, salidaHotel);
            if (motivo is not null)
            {
                item.Resultado = "omitida";
                item.Motivo = motivo;
                resultado.Omitidas++;
                continue;
            }

            var existente = existentes.FirstOrDefault(x => x.Entrada == fecha && x.Salida == salidaHotel
                && x.PlanHotelId == plan.Id && x.TransporteIdaId == ida!.Id && x.TransporteVueltaId == vuelta!.Id);
            if (existente is not null)
            {
                item.Resultado = "existente";
                item.SalidaPaqueteId = existente.Id;
                resultado.Existentes++;
                continue;
            }

            if (modelo.SoloVistaPrevia)
            {
                item.Resultado = "por_crear";
                resultado.PorCrear++;
                continue;
            }

            var nueva = new SalidasPaquete
            {
                PaqueteId = paqueteId,
                Entrada = fecha,
                Salida = salidaHotel,
                PlanHotelId = plan.Id,
                TransporteIdaId = ida!.Id,
                TransporteVueltaId = vuelta!.Id,
                PrecioBasePersona = modelo.PrecioBasePersona!.Value,
                Publicada = false
            };
            _db.SalidasPaquetes.Add(nueva);
            nuevas.Add((nueva, item));
        }

        if (nuevas.Count > 0)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                await _db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }

            foreach (var (nueva, item) in nuevas)
            {
                item.Resultado = "creada";
                item.SalidaPaqueteId = nueva.Id;
            }

            resultado.Creadas = nuevas.Count;
        }

        return Ok(ApiResponse<ResultadoLoteSalidasModel>.Ok(resultado));
    }

    /// <summary>
    /// Edita precio y servicios base para futuras solicitudes. Protege las selecciones ya registradas en reservas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/paquetes/{paqueteId:int}/salidas/{salidaId:int}")]
    [ProducesResponseType<ApiResponse<SalidaPaqueteAdminModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarSalidaPaquete(int paqueteId, int salidaId, ActualizarSalidaPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var salidaPaquete = await _db.SalidasPaquetes
            .Include(x => x.Paquete)
            .FirstOrDefaultAsync(x => x.Id == salidaId && x.PaqueteId == paqueteId && !x.Eliminado && !x.Paquete.Eliminado, ct);
        if (salidaPaquete is null)
            return NotFound(ApiResponse.Error("Salida no encontrada", "SALIDA_NO_ENCONTRADA"));

        var entrada = modelo.Entrada is null ? salidaPaquete.Entrada : HoraHonduras.Normalizar(modelo.Entrada.Value).Date;
        var salida = modelo.Salida is null ? salidaPaquete.Salida : HoraHonduras.Normalizar(modelo.Salida.Value).Date;
        var planId = modelo.PlanHotelId ?? salidaPaquete.PlanHotelId;
        var idaId = modelo.IdaId ?? salidaPaquete.TransporteIdaId;
        var vueltaId = modelo.VueltaId ?? salidaPaquete.TransporteVueltaId;

        var cambiaServicios = entrada != salidaPaquete.Entrada || salida != salidaPaquete.Salida
            || planId != salidaPaquete.PlanHotelId || idaId != salidaPaquete.TransporteIdaId || vueltaId != salidaPaquete.TransporteVueltaId;

        if (cambiaServicios)
        {
            var estadosActivos = new List<int>();
            foreach (var codigo in EstadosReservaCodigo.ConCupoApartado)
                estadosActivos.Add(await _db.IdCatalogoAsync<EstadosReserva>(codigo, ct));

            var conReservas = await _db.Reservas.AnyAsync(x => x.SalidaPaqueteId == salidaId && !x.Eliminado
                && estadosActivos.Contains(x.EstadoReservaId), ct);
            if (conReservas)
                return Conflict(ApiResponse.Error(
                    "La salida tiene reservas activas; el cambio de servicios se gestiona como contingencia", "REQUIERE_CONTINGENCIA"));

            if (entrada < HoraHonduras.Hoy())
                return UnprocessableEntity(ApiResponse.Error("La fecha de entrada ya pasó", "FECHAS_INVALIDAS"));

            var error = await ValidarCompatibilidadAsync(salidaPaquete.Paquete.DestinoId, planId, idaId, vueltaId, entrada, salida, ct);
            if (error is not null)
                return UnprocessableEntity(ApiResponse.Error(error, "SALIDA_INCOMPATIBLE"));

            salidaPaquete.Entrada = entrada;
            salidaPaquete.Salida = salida;
            salidaPaquete.PlanHotelId = planId;
            salidaPaquete.TransporteIdaId = idaId;
            salidaPaquete.TransporteVueltaId = vueltaId;
        }

        if (modelo.PrecioBasePersona is not null)
            salidaPaquete.PrecioBasePersona = modelo.PrecioBasePersona.Value;

        await _db.SaveChangesAsync(ct);

        var detalle = await ConsultarAsync(salidaPaquete.Id, ct);
        return Ok(ApiResponse<SalidaPaqueteAdminModel>.Ok(detalle!));
    }

    /// <summary>
    /// Marca una fecha como publicada o la oculta. Para publicarla revisa que sus servicios se puedan vender.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/paquetes/{paqueteId:int}/salidas/{salidaId:int}/publicacion")]
    [ProducesResponseType<ApiResponse<PublicacionSalidaPaqueteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublicarSalidaPaquete(int paqueteId, int salidaId, PublicarSalidaPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var salidaPaquete = await _db.SalidasPaquetes
            .Include(x => x.Paquete)
            .FirstOrDefaultAsync(x => x.Id == salidaId && x.PaqueteId == paqueteId && !x.Eliminado && !x.Paquete.Eliminado, ct);
        if (salidaPaquete is null)
            return NotFound(ApiResponse.Error("Salida no encontrada", "SALIDA_NO_ENCONTRADA"));

        if (modelo.Publicada == true)
        {
            var error = await ValidarVendibleAsync(salidaPaquete, ct);
            if (error is not null)
                return UnprocessableEntity(ApiResponse.Error(error, "SERVICIOS_NO_VENDIBLES"));
        }

        salidaPaquete.Publicada = modelo.Publicada!.Value;
        await _db.SaveChangesAsync(ct);

        return Ok(ApiResponse<PublicacionSalidaPaqueteModel>.Ok(new PublicacionSalidaPaqueteModel
        {
            SalidaId = salidaPaquete.Id,
            PaqueteId = salidaPaquete.PaqueteId,
            Publicada = salidaPaquete.Publicada
        }));
    }

    /// <summary>
    /// Devuelve el motivo de incompatibilidad o null. Misma regla que el cotizador.
    /// </summary>
    private async Task<string?> ValidarCompatibilidadAsync(
        int destinoPaqueteId, int planId, int idaId, int vueltaId, DateTime entrada, DateTime salida, CancellationToken ct)
    {
        if (salida <= entrada)
            return "La salida del hotel debe ser posterior a la entrada";

        if (idaId == vueltaId)
            return "La ida y la vuelta deben ser salidas distintas";

        var plan = await _db.PlanesHotels.AsNoTracking()
            .Include(x => x.Hotel)
            .FirstOrDefaultAsync(x => x.Id == planId && !x.Eliminado, ct);
        if (plan is null || plan.Hotel.Eliminado)
            return "El plan de hotel no existe";

        if (plan.Hotel.DestinoId != destinoPaqueteId)
            return "El hotel no está en el destino del paquete";

        if (plan.VigenteDesde.Date > entrada || (plan.VigenteHasta is not null && plan.VigenteHasta.Value.Date < salida.AddDays(-1)))
            return "El plan no está vigente para todas las noches";

        var tramos = await _db.SalidasTransportes.AsNoTracking()
            .Include(x => x.Servicio)
            .Where(x => (x.Id == idaId || x.Id == vueltaId) && !x.Eliminado)
            .ToListAsync(ct);
        var ida = tramos.FirstOrDefault(x => x.Id == idaId);
        var vuelta = tramos.FirstOrDefault(x => x.Id == vueltaId);
        if (ida is null || vuelta is null)
            return "El transporte de ida o de vuelta no existe";

        var destinoHotel = plan.Hotel.DestinoId;
        var compatible = ida.Servicio.DestinoId == destinoHotel
                         && vuelta.Servicio.OrigenId == destinoHotel
                         && ida.Servicio.OrigenId == vuelta.Servicio.DestinoId
                         && (ida.SaleEn.Date == entrada || ida.LlegaEn.Date == entrada)
                         && vuelta.SaleEn.Date == salida;

        return compatible ? null : "Los horarios de ida y vuelta no coinciden con el destino y las fechas del hotel";
    }

    /// <summary>
    /// Una salida es vendible si es compatible, su fecha no pasó, el plan y el hotel están activos
    /// y ambos tramos siguen programados.
    /// </summary>
    private async Task<string?> ValidarVendibleAsync(SalidasPaquete salidaPaquete, CancellationToken ct)
    {
        var ahora = HoraHonduras.Ahora();
        if (salidaPaquete.Entrada.Date < ahora.Date)
            return "La fecha de entrada ya pasó";

        var compatibilidad = await ValidarCompatibilidadAsync(salidaPaquete.Paquete.DestinoId, salidaPaquete.PlanHotelId,
            salidaPaquete.TransporteIdaId, salidaPaquete.TransporteVueltaId, salidaPaquete.Entrada.Date, salidaPaquete.Salida.Date, ct);
        if (compatibilidad is not null)
            return compatibilidad;

        var plan = await _db.PlanesHotels.AsNoTracking().Include(x => x.Hotel)
            .FirstAsync(x => x.Id == salidaPaquete.PlanHotelId, ct);
        if (!plan.Activo || !plan.Hotel.Activo)
            return "El plan o el hotel están inactivos";

        var programadaId = await _db.IdCatalogoAsync<EstadosSalidaTransporte>(EstadosSalidaCodigo.Programada, ct);
        var tramos = await _db.SalidasTransportes.AsNoTracking()
            .Include(x => x.Servicio)
            .Where(x => x.Id == salidaPaquete.TransporteIdaId || x.Id == salidaPaquete.TransporteVueltaId)
            .ToListAsync(ct);

        if (tramos.Any(x => x.EstadoSalidaTransporteId != programadaId || x.SaleEn <= ahora || !x.Servicio.Activo || x.Servicio.Eliminado))
            return "Algún tramo de transporte no está programado o ya partió";

        return null;
    }

    private static string? MotivoOmision(
        SalidasTransporte? ida, SalidasTransporte? vuelta, int programadaId, DateTime ahora, PlanesHotel plan,
        List<DisponibilidadHotel> noches, DateTime entrada, DateTime salida)
    {
        if (ida is null)
            return "No hay salida de ida programada a esa hora";
        if (vuelta is null)
            return "No hay salida de vuelta programada a esa hora";
        if (ida.EstadoSalidaTransporteId != programadaId || ida.SaleEn <= ahora)
            return "La salida de ida no está programada";
        if (vuelta.EstadoSalidaTransporteId != programadaId)
            return "La salida de vuelta no está programada";
        if (plan.VigenteDesde.Date > entrada || (plan.VigenteHasta is not null && plan.VigenteHasta.Value.Date < salida.AddDays(-1)))
            return "El plan no está vigente para todas las noches";

        for (var noche = entrada; noche < salida; noche = noche.AddDays(1))
        {
            var fila = noches.FirstOrDefault(x => x.Noche.Date == noche);
            if (fila is null)
                return $"El hotel no tiene cupo cargado para la noche del {noche:yyyy-MM-dd}";
            if (fila.Cerrado)
                return $"La noche del {noche:yyyy-MM-dd} está cerrada";
        }

        return null;
    }

    private static int DiaIso(DateTime fecha) => ((int)fecha.DayOfWeek + 6) % 7 + 1;

    private Task<bool> PaqueteExisteAsync(int paqueteId, CancellationToken ct) =>
        _db.Paquetes.AnyAsync(x => x.Id == paqueteId && !x.Eliminado, ct);

    private async Task<SalidaPaqueteAdminModel?> ConsultarAsync(int salidaId, CancellationToken ct) =>
        await Proyectar(_db.SalidasPaquetes.AsNoTracking().Where(x => x.Id == salidaId && !x.Eliminado))
            .FirstOrDefaultAsync(ct);

    private IQueryable<SalidaPaqueteAdminModel> Proyectar(IQueryable<SalidasPaquete> query)
    {
        var activos = EstadosReservaCodigo.ConCupoApartado;

        return query.Select(x => new SalidaPaqueteAdminModel
        {
            SalidaId = x.Id,
            PaqueteId = x.PaqueteId,
            Entrada = x.Entrada,
            Salida = x.Salida,
            PlanHotelId = x.PlanHotelId,
            PlanNombre = x.PlanHotel.Nombre,
            HotelId = x.PlanHotel.HotelId,
            HotelNombre = x.PlanHotel.Hotel.Nombre,
            PlanActivo = x.PlanHotel.Activo && x.PlanHotel.Hotel.Activo,
            Ida = new TramoSalidaPaqueteModel
            {
                SalidaTransporteId = x.TransporteIdaId,
                ServicioId = x.TransporteIda.ServicioId,
                Operador = x.TransporteIda.Servicio.Operador,
                Origen = x.TransporteIda.Servicio.Origen.Nombre,
                Destino = x.TransporteIda.Servicio.Destino.Nombre,
                SaleEn = x.TransporteIda.SaleEn,
                LlegaEn = x.TransporteIda.LlegaEn,
                Estado = x.TransporteIda.EstadoSalidaTransporte.Codigo,
                CupoAgencia = x.TransporteIda.CupoAgencia,
                AsientosOcupados = x.TransporteIda.AsientosOcupados
            },
            Vuelta = new TramoSalidaPaqueteModel
            {
                SalidaTransporteId = x.TransporteVueltaId,
                ServicioId = x.TransporteVuelta.ServicioId,
                Operador = x.TransporteVuelta.Servicio.Operador,
                Origen = x.TransporteVuelta.Servicio.Origen.Nombre,
                Destino = x.TransporteVuelta.Servicio.Destino.Nombre,
                SaleEn = x.TransporteVuelta.SaleEn,
                LlegaEn = x.TransporteVuelta.LlegaEn,
                Estado = x.TransporteVuelta.EstadoSalidaTransporte.Codigo,
                CupoAgencia = x.TransporteVuelta.CupoAgencia,
                AsientosOcupados = x.TransporteVuelta.AsientosOcupados
            },
            PrecioBasePersona = x.PrecioBasePersona,
            Publicada = x.Publicada,
            OpcionesActivas = x.OpcionesPaquetes.Count(o => o.Activa && !o.Eliminado),
            ReservasActivas = x.Reservas.Count(r => !r.Eliminado && activos.Contains(r.EstadoReserva.Codigo))
        });
    }
}
