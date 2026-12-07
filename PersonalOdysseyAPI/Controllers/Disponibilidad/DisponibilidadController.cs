using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Disponibilidad.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Disponibilidad;

/// <summary>
/// Búsqueda para armar un viaje y cotización. Los resultados no apartan cupo: la reserva vuelve a verificar bajo bloqueo.
/// </summary>
[ApiController]
public class DisponibilidadController : ControllerBase
{
    private const int MaximoNoches = 30;

    private readonly PersonalOdysseyEntities _db;

    public DisponibilidadController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Hoteles y planes activos con vigencia y cupo en todas las noches solicitadas.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/disponibilidad/hoteles")]
    [ProducesResponseType<ApiResponse<List<HotelDisponibleModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarHoteles([FromQuery] BuscarHotelesModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var entrada = HoraHonduras.Normalizar(filtro.Entrada!.Value).Date;
        var salida = HoraHonduras.Normalizar(filtro.Salida!.Value).Date;
        var noches = (salida - entrada).Days;

        if (noches < 1 || noches > MaximoNoches)
            return UnprocessableEntity(ApiResponse.Error($"La estancia debe ser de 1 a {MaximoNoches} noches", "FECHAS_INVALIDAS"));

        if (entrada < HoraHonduras.Hoy())
            return UnprocessableEntity(ApiResponse.Error("La fecha de entrada ya pasó", "FECHAS_INVALIDAS"));

        if (filtro.Habitaciones > filtro.Viajeros)
            return UnprocessableEntity(ApiResponse.Error("Las habitaciones no pueden superar a los viajeros", "HABITACIONES_INVALIDAS"));

        var ultimaNoche = salida.AddDays(-1);
        var planesQuery = _db.PlanesHotels.AsNoTracking()
            .Where(x => x.Activo && !x.Eliminado && x.Hotel.Activo && !x.Hotel.Eliminado
                        && x.Hotel.DestinoId == filtro.DestinoId
                        && x.VigenteDesde <= entrada && (x.VigenteHasta == null || x.VigenteHasta >= ultimaNoche));

        if (filtro.TipoAlimentacionId is not null)
            planesQuery = planesQuery.Where(x => x.TipoAlimentacionId == filtro.TipoAlimentacionId);

        var planes = await planesQuery
            .OrderBy(x => x.Hotel.Nombre).ThenBy(x => x.TarifaNoche)
            .Select(x => new
            {
                x.HotelId,
                Hotel = x.Hotel.Nombre,
                x.Hotel.Direccion,
                Plan = new PlanDisponibleModel
                {
                    PlanHotelId = x.Id,
                    Nombre = x.Nombre,
                    Descripcion = x.Descripcion,
                    TipoAlimentacionId = x.TipoAlimentacionId,
                    Alimentacion = x.TipoAlimentacion.Nombre,
                    TarifaNoche = x.TarifaNoche,
                    TarifaEstancia = x.TarifaNoche * noches * filtro.Habitaciones
                }
            })
            .ToListAsync(ct);

        var hotelIds = planes.Select(x => x.HotelId).Distinct().ToList();
        var cupos = await _db.DisponibilidadHotels.AsNoTracking()
            .Where(x => hotelIds.Contains(x.HotelId) && x.Noche >= entrada && x.Noche < salida && !x.Eliminado && !x.Cerrado)
            .GroupBy(x => x.HotelId)
            .Select(g => new { HotelId = g.Key, Noches = g.Count(), Minimo = g.Min(x => x.CupoAgencia - x.HabitacionesOcupadas) })
            .ToListAsync(ct);

        var disponibles = cupos
            .Where(x => x.Noches == noches && x.Minimo >= filtro.Habitaciones)
            .ToDictionary(x => x.HotelId, x => x.Minimo);

        var hoteles = planes
            .Where(x => disponibles.ContainsKey(x.HotelId))
            .GroupBy(x => new { x.HotelId, x.Hotel, x.Direccion })
            .Select(g => new HotelDisponibleModel
            {
                HotelId = g.Key.HotelId,
                Nombre = g.Key.Hotel,
                Direccion = g.Key.Direccion,
                HabitacionesDisponibles = disponibles[g.Key.HotelId],
                Planes = g.Select(x => x.Plan).ToList()
            })
            .ToList();

        return Ok(ApiResponse<List<HotelDisponibleModel>>.Ok(hoteles));
    }

    /// <summary>
    /// Horarios programados de un tramo con cupo para los viajeros. Para ida y vuelta se consulta cada sentido por separado.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/disponibilidad/transporte")]
    [ProducesResponseType<ApiResponse<List<SalidaTransporteDisponibleModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> BuscarTransporte([FromQuery] BuscarTransporteModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var desde = HoraHonduras.Normalizar(filtro.Desde!.Value).Date;
        var hasta = HoraHonduras.Normalizar(filtro.Hasta ?? filtro.Desde.Value).Date.AddDays(1);

        if (hasta <= desde || (hasta - desde).TotalDays > 62)
            return UnprocessableEntity(ApiResponse.Error("El rango de fechas debe ser de hasta 62 días", "FECHAS_INVALIDAS"));

        var ahora = HoraHonduras.Ahora();
        var query = _db.SalidasTransportes.AsNoTracking()
            .Where(x => !x.Eliminado && x.EstadoSalidaTransporte.Codigo == EstadosSalidaCodigo.Programada
                        && x.Servicio.Activo && !x.Servicio.Eliminado
                        && x.Servicio.OrigenId == filtro.OrigenId && x.Servicio.DestinoId == filtro.DestinoId
                        && x.SaleEn >= desde && x.SaleEn < hasta && x.SaleEn > ahora
                        && x.CupoAgencia - x.AsientosOcupados >= filtro.Viajeros);

        if (filtro.MedioId is not null)
            query = query.Where(x => x.Servicio.MedioTransporteId == filtro.MedioId);

        var salidas = await query
            .OrderBy(x => x.SaleEn).ThenBy(x => x.TarifaPersona)
            .Select(x => new SalidaTransporteDisponibleModel
            {
                SalidaId = x.Id,
                ServicioId = x.ServicioId,
                Operador = x.Servicio.Operador,
                Medio = x.Servicio.MedioTransporte.Nombre,
                Origen = x.Servicio.Origen.Nombre,
                Destino = x.Servicio.Destino.Nombre,
                SaleEn = x.SaleEn,
                LlegaEn = x.LlegaEn,
                TarifaPersona = x.TarifaPersona,
                AsientosDisponibles = x.CupoAgencia - x.AsientosOcupados
            })
            .Take(200)
            .ToListAsync(ct);

        return Ok(ApiResponse<List<SalidaTransporteDisponibleModel>>.Ok(salidas));
    }

    /// <summary>
    /// Calcula precio, descuento e impuestos estimados sin apartar cupo. Devuelve un token de cotización de corta vigencia.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpPost("api/cotizaciones")]
    [ProducesResponseType<ApiResponse<CotizacionRespuestaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CotizarViaje(CotizarViajeModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var resultado = await Cotizador.CotizarAsync(_db, modelo, null, verificarCupo: true, ct);
        if (!resultado.Exito)
            return StatusCode(resultado.Status, ApiResponse.Error(resultado.Mensaje!, resultado.ErrorCode!));

        var rtn = ReservaReglas.Limpiar(modelo.RtnComprador);
        var (token, expira) = CotizacionToken.Emitir(User.ClienteId(), resultado.Cotizacion!, rtn);

        return Ok(ApiResponse<CotizacionRespuestaModel>.Ok(new CotizacionRespuestaModel
        {
            Cotizacion = resultado.Cotizacion!,
            RtnComprador = rtn,
            TokenCotizacion = token,
            ExpiraEn = expira
        }));
    }
}
