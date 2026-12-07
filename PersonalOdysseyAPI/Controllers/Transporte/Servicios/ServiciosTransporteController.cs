using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Transporte.Servicios.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Transporte.Servicios;

[ApiController]
public class ServiciosTransporteController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public ServiciosTransporteController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista rutas y operadores, incluyendo registros inactivos para administración.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/transporte/servicios")]
    [ProducesResponseType<ApiResponse<PaginaModel<ServicioTransporteModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarServicios([FromQuery] ListarServiciosModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.ServiciosTransportes.AsNoTracking().Where(x => !x.Eliminado);

        if (filtro.OrigenId is not null)
            query = query.Where(x => x.OrigenId == filtro.OrigenId);
        if (filtro.DestinoId is not null)
            query = query.Where(x => x.DestinoId == filtro.DestinoId);
        if (filtro.MedioId is not null)
            query = query.Where(x => x.MedioTransporteId == filtro.MedioId);
        if (filtro.Activo is not null)
            query = query.Where(x => x.Activo == filtro.Activo);

        var pagina = await Proyectar(query
                .OrderBy(x => x.Origen.Nombre).ThenBy(x => x.Destino.Nombre).ThenBy(x => x.Operador).ThenBy(x => x.Id))
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<ServicioTransporteModel>>.Ok(pagina));
    }

    /// <summary>
    /// Crea una ruta y su operador. Exige origen y destino diferentes.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/transporte/servicios")]
    [ProducesResponseType<ApiResponse<ServicioTransporteModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearServicio(CrearServicioModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (modelo.OrigenId == modelo.DestinoId)
            return UnprocessableEntity(ApiResponse.Error("El origen y el destino deben ser diferentes", "RUTA_INVALIDA"));

        var lugares = await _db.Destinos.AsNoTracking()
            .Where(x => (x.Id == modelo.OrigenId || x.Id == modelo.DestinoId) && !x.Eliminado)
            .CountAsync(ct);
        if (lugares != 2)
            return UnprocessableEntity(ApiResponse.Error("El origen o el destino no existe", "RUTA_INVALIDA"));

        var medioExiste = await _db.MediosTransportes.AnyAsync(x => x.Id == modelo.MedioId && !x.Eliminado, ct);
        if (!medioExiste)
            return UnprocessableEntity(ApiResponse.Error("El medio de transporte no existe", "MEDIO_INVALIDO"));

        var servicio = new ServiciosTransporte
        {
            OrigenId = modelo.OrigenId,
            DestinoId = modelo.DestinoId,
            MedioTransporteId = modelo.MedioId,
            Operador = modelo.Operador.Trim(),
            Contacto = ReservaReglas.Limpiar(modelo.Contacto),
            Activo = true
        };

        _db.ServiciosTransportes.Add(servicio);
        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.ServiciosTransportes.AsNoTracking().Where(x => x.Id == servicio.Id)).FirstAsync(ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ServicioTransporteModel>.Ok(detalle));
    }

    /// <summary>
    /// Actualiza datos operativos. La ruta no se edita para que el historial conserve su sentido.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/transporte/servicios/{servicioId:int}")]
    [ProducesResponseType<ApiResponse<ServicioTransporteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarServicio(int servicioId, ActualizarServicioModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var servicio = await _db.ServiciosTransportes.FirstOrDefaultAsync(x => x.Id == servicioId && !x.Eliminado, ct);
        if (servicio is null)
            return NotFound(ApiResponse.Error("Servicio no encontrado", "SERVICIO_NO_ENCONTRADO"));

        if (modelo.Operador is not null)
            servicio.Operador = modelo.Operador.Trim();
        if (modelo.Contacto is not null)
            servicio.Contacto = ReservaReglas.Limpiar(modelo.Contacto);
        if (modelo.Activo is not null)
            servicio.Activo = modelo.Activo.Value;

        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.ServiciosTransportes.AsNoTracking().Where(x => x.Id == servicio.Id)).FirstAsync(ct);
        return Ok(ApiResponse<ServicioTransporteModel>.Ok(detalle));
    }

    private static IQueryable<ServicioTransporteModel> Proyectar(IQueryable<ServiciosTransporte> query) =>
        query.Select(x => new ServicioTransporteModel
        {
            ServicioId = x.Id,
            OrigenId = x.OrigenId,
            Origen = x.Origen.Nombre,
            DestinoId = x.DestinoId,
            Destino = x.Destino.Nombre,
            MedioId = x.MedioTransporteId,
            MedioCodigo = x.MedioTransporte.Codigo,
            Medio = x.MedioTransporte.Nombre,
            Operador = x.Operador,
            Contacto = x.Contacto,
            Activo = x.Activo
        });
}
