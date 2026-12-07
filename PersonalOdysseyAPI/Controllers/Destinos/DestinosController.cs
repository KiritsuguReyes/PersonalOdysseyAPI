using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Destinos.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Destinos;

[ApiController]
public class DestinosController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public DestinosController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista destinos activos e inactivos para administración y selección de rutas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/destinos")]
    [ProducesResponseType<ApiResponse<PaginaModel<DestinoModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarDestinos([FromQuery] ListarDestinosModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Destinos.AsNoTracking().Where(x => !x.Eliminado);

        var q = ReservaReglas.Limpiar(filtro.Q);
        if (q is not null)
        {
            var patron = $"%{q}%";
            query = query.Where(x => EF.Functions.ILike(x.Nombre, patron) || EF.Functions.ILike(x.Departamento, patron));
        }

        if (filtro.Activo is not null)
            query = query.Where(x => x.Activo == filtro.Activo);

        var pagina = await query
            .OrderBy(x => x.Departamento).ThenBy(x => x.Nombre)
            .Select(x => new DestinoModel
            {
                DestinoId = x.Id,
                Nombre = x.Nombre,
                Departamento = x.Departamento,
                Activo = x.Activo,
                FechaCreacion = x.FechaCreacion,
                FechaModificacion = x.FechaModificacion
            })
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<DestinoModel>>.Ok(pagina));
    }

    /// <summary>
    /// Registra un lugar que se podrá usar como origen o destino.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/destinos")]
    [ProducesResponseType<ApiResponse<DestinoModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearDestino(CrearDestinoModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var nombre = modelo.Nombre.Trim();
        var departamento = modelo.Departamento.Trim();

        if (await ExisteDuplicadoAsync(nombre, departamento, null, ct))
            return Conflict(ApiResponse.Error("Ya existe un destino con ese nombre en el departamento", "DESTINO_DUPLICADO"));

        var destino = new Destino { Nombre = nombre, Departamento = departamento, Activo = true };
        _db.Destinos.Add(destino);
        await _db.SaveChangesAsync(ct);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<DestinoModel>.Ok(Mapear(destino)));
    }

    /// <summary>
    /// Renombra o activa/desactiva un lugar, conservando las relaciones existentes.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/destinos/{destinoId:int}")]
    [ProducesResponseType<ApiResponse<DestinoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarDestino(int destinoId, ActualizarDestinoModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var destino = await _db.Destinos.FirstOrDefaultAsync(x => x.Id == destinoId && !x.Eliminado, ct);
        if (destino is null)
            return NotFound(ApiResponse.Error("Destino no encontrado", "DESTINO_NO_ENCONTRADO"));

        var nombre = ReservaReglas.Limpiar(modelo.Nombre) ?? destino.Nombre;
        var departamento = ReservaReglas.Limpiar(modelo.Departamento) ?? destino.Departamento;

        if ((nombre != destino.Nombre || departamento != destino.Departamento)
            && await ExisteDuplicadoAsync(nombre, departamento, destino.Id, ct))
            return Conflict(ApiResponse.Error("Ya existe un destino con ese nombre en el departamento", "DESTINO_DUPLICADO"));

        if (modelo.Activo == false && destino.Activo && await DestinoEnUsoAsync(destino.Id, ct))
            return Conflict(ApiResponse.Error(
                "El destino tiene paquetes publicados o salidas publicadas próximas", "DESTINO_EN_USO"));

        destino.Nombre = nombre;
        destino.Departamento = departamento;
        if (modelo.Activo is not null)
            destino.Activo = modelo.Activo.Value;

        await _db.SaveChangesAsync(ct);
        return Ok(ApiResponse<DestinoModel>.Ok(Mapear(destino)));
    }

    private Task<bool> ExisteDuplicadoAsync(string nombre, string departamento, int? excluirId, CancellationToken ct) =>
        _db.Destinos.AnyAsync(x => x.Id != excluirId && x.Nombre.ToLower() == nombre.ToLower()
                                   && x.Departamento.ToLower() == departamento.ToLower(), ct);

    private async Task<bool> DestinoEnUsoAsync(int destinoId, CancellationToken ct)
    {
        var hoy = HoraHonduras.Hoy();

        var paquetesPublicados = await _db.Paquetes
            .AnyAsync(x => x.DestinoId == destinoId && x.Publicado && !x.Eliminado, ct);
        if (paquetesPublicados)
            return true;

        return await _db.SalidasPaquetes.AnyAsync(x => x.Publicada && !x.Eliminado && x.Entrada >= hoy
                                                       && x.PlanHotel.Hotel.DestinoId == destinoId
                                                       && x.PlanHotel.Hotel.Activo && !x.PlanHotel.Hotel.Eliminado, ct);
    }

    private static DestinoModel Mapear(Destino x) => new()
    {
        DestinoId = x.Id,
        Nombre = x.Nombre,
        Departamento = x.Departamento,
        Activo = x.Activo,
        FechaCreacion = x.FechaCreacion,
        FechaModificacion = x.FechaModificacion
    };
}
