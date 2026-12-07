using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Hoteles.Planes.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Hoteles.Planes;

[ApiController]
public class PlanesHotelController : ControllerBase
{
    private const decimal TarifaMaxima = 1_000_000m;

    private readonly PersonalOdysseyEntities _db;

    public PlanesHotelController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista los planes del hotel con alimentación, vigencia y tarifa.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/hoteles/{hotelId:int}/planes")]
    [ProducesResponseType<ApiResponse<List<PlanHotelModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPlanesHotel(int hotelId, [FromQuery] ListarPlanesHotelModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await HotelExisteAsync(hotelId, ct))
            return NotFound(ApiResponse.Error("Hotel no encontrado", "HOTEL_NO_ENCONTRADO"));

        var query = _db.PlanesHotels.AsNoTracking().Where(x => x.HotelId == hotelId && !x.Eliminado);
        if (filtro.Activo is not null)
            query = query.Where(x => x.Activo == filtro.Activo);

        var planes = await Proyectar(query.OrderBy(x => x.Nombre).ThenBy(x => x.Id)).ToListAsync(ct);
        return Ok(ApiResponse<List<PlanHotelModel>>.Ok(planes));
    }

    /// <summary>
    /// Agrega un plan de hospedaje con tipo de alimentación y tarifa por noche.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/hoteles/{hotelId:int}/planes")]
    [ProducesResponseType<ApiResponse<PlanHotelModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearPlanHotel(int hotelId, CrearPlanHotelModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await HotelExisteAsync(hotelId, ct))
            return NotFound(ApiResponse.Error("Hotel no encontrado", "HOTEL_NO_ENCONTRADO"));

        var desde = HoraHonduras.Normalizar(modelo.Desde!.Value).Date;
        var hasta = HoraHonduras.Normalizar(modelo.Hasta)?.Date;

        var error = await ValidarAsync(modelo.TarifaNoche, desde, hasta, modelo.TipoAlimentacionId, ct);
        if (error is not null)
            return error;

        var plan = new PlanesHotel
        {
            HotelId = hotelId,
            Nombre = modelo.Nombre.Trim(),
            Descripcion = ReservaReglas.Limpiar(modelo.Descripcion),
            TipoAlimentacionId = modelo.TipoAlimentacionId,
            TarifaNoche = modelo.TarifaNoche,
            VigenteDesde = desde,
            VigenteHasta = hasta,
            Activo = true
        };

        _db.PlanesHotels.Add(plan);
        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.PlanesHotels.AsNoTracking().Where(x => x.Id == plan.Id)).FirstAsync(ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<PlanHotelModel>.Ok(detalle));
    }

    /// <summary>
    /// Actualiza el plan para nuevas ventas. Los importes ya acordados permanecen en el historial de reserva.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/hoteles/{hotelId:int}/planes/{planId:int}")]
    [ProducesResponseType<ApiResponse<PlanHotelModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarPlanHotel(int hotelId, int planId, ActualizarPlanHotelModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var plan = await _db.PlanesHotels
            .FirstOrDefaultAsync(x => x.Id == planId && x.HotelId == hotelId && !x.Eliminado && !x.Hotel.Eliminado, ct);
        if (plan is null)
            return NotFound(ApiResponse.Error("El plan no pertenece al hotel", "PLAN_NO_ENCONTRADO"));

        var desde = modelo.Desde is null ? plan.VigenteDesde : HoraHonduras.Normalizar(modelo.Desde.Value).Date;
        var hasta = modelo.SinFechaFin == true
            ? null
            : modelo.Hasta is null ? plan.VigenteHasta : HoraHonduras.Normalizar(modelo.Hasta.Value).Date;
        var tarifa = modelo.TarifaNoche ?? plan.TarifaNoche;
        var tipoId = modelo.TipoAlimentacionId ?? plan.TipoAlimentacionId;

        var error = await ValidarAsync(tarifa, desde, hasta, tipoId, ct);
        if (error is not null)
            return error;

        if (modelo.Nombre is not null)
            plan.Nombre = modelo.Nombre.Trim();
        if (modelo.Descripcion is not null)
            plan.Descripcion = ReservaReglas.Limpiar(modelo.Descripcion);
        if (modelo.Activo is not null)
            plan.Activo = modelo.Activo.Value;

        plan.TarifaNoche = tarifa;
        plan.TipoAlimentacionId = tipoId;
        plan.VigenteDesde = desde;
        plan.VigenteHasta = hasta;

        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.PlanesHotels.AsNoTracking().Where(x => x.Id == plan.Id)).FirstAsync(ct);
        return Ok(ApiResponse<PlanHotelModel>.Ok(detalle));
    }

    private async Task<IActionResult?> ValidarAsync(decimal tarifa, DateTime desde, DateTime? hasta, int tipoAlimentacionId, CancellationToken ct)
    {
        if (tarifa <= 0 || tarifa > TarifaMaxima || decimal.Round(tarifa, 2) != tarifa)
            return UnprocessableEntity(ApiResponse.Error(
                "La tarifa por noche debe ser mayor que cero y tener como máximo dos decimales", "TARIFA_INVALIDA"));

        if (hasta is not null && hasta < desde)
            return UnprocessableEntity(ApiResponse.Error(
                "La fecha de fin de vigencia no puede ser anterior al inicio", "VIGENCIA_INVALIDA"));

        var tipoExiste = await _db.TiposAlimentacions.AnyAsync(x => x.Id == tipoAlimentacionId && !x.Eliminado, ct);
        if (!tipoExiste)
            return UnprocessableEntity(ApiResponse.Error("El tipo de alimentación no existe", "TIPO_ALIMENTACION_INVALIDO"));

        return null;
    }

    private Task<bool> HotelExisteAsync(int hotelId, CancellationToken ct) =>
        _db.Hoteles.AnyAsync(x => x.Id == hotelId && !x.Eliminado, ct);

    private static IQueryable<PlanHotelModel> Proyectar(IQueryable<PlanesHotel> query) =>
        query.Select(x => new PlanHotelModel
        {
            PlanId = x.Id,
            HotelId = x.HotelId,
            Nombre = x.Nombre,
            Descripcion = x.Descripcion,
            TipoAlimentacionId = x.TipoAlimentacionId,
            TipoAlimentacionCodigo = x.TipoAlimentacion.Codigo,
            TipoAlimentacion = x.TipoAlimentacion.Nombre,
            TarifaNoche = x.TarifaNoche,
            VigenteDesde = x.VigenteDesde,
            VigenteHasta = x.VigenteHasta,
            Activo = x.Activo
        });
}
