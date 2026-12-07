using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Notificaciones.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Notificaciones;

/// <summary>
/// Avisos de la campanita del cliente. Cada aviso enlaza a su reserva.
/// </summary>
[ApiController]
public class NotificacionesController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public NotificacionesController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Avisos propios en orden reciente y el total pendiente de lectura.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpGet("api/notificaciones")]
    [ProducesResponseType<ApiResponse<NotificacionesPaginaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarNotificaciones([FromQuery] FiltroNotificacionesModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = MisAvisos().AsNoTracking();
        if (filtro.SoloNoLeidas)
            query = query.Where(x => x.LeidaEn == null);

        var pagina = await query
            .OrderByDescending(x => x.EnviadaEn).ThenByDescending(x => x.Id)
            .Select(x => new NotificacionModel
            {
                NotificacionId = x.Id,
                ReservaId = x.ReservaId,
                Mensaje = x.Mensaje,
                EnviadaEn = x.EnviadaEn,
                LeidaEn = x.LeidaEn
            })
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<NotificacionesPaginaModel>.Ok(new NotificacionesPaginaModel
        {
            Pagina = pagina.Pagina,
            Tamano = pagina.Tamano,
            Items = pagina.Items,
            Total = pagina.Total,
            NoLeidas = await MisAvisos().CountAsync(x => x.LeidaEn == null, ct)
        }));
    }

    /// <summary>
    /// Marca un aviso como leído. Si ya estaba leído conserva la fecha original.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpPatch("api/notificaciones/{notificacionId:int}/lectura")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarcarNotificacionLeida(int notificacionId, CancellationToken ct)
    {
        var aviso = await MisAvisos().FirstOrDefaultAsync(x => x.Id == notificacionId, ct);
        if (aviso is null)
            return NotFound(ApiResponse.Error("Aviso no encontrado", "NOTIFICACION_NO_ENCONTRADA"));

        if (aviso.LeidaEn is null)
        {
            aviso.LeidaEn = HoraHonduras.Ahora();
            await _db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    /// <summary>
    /// Marca como leídos los avisos propios pendientes hasta el momento de la solicitud.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Cliente)]
    [HttpPatch("api/notificaciones/lectura")]
    [ProducesResponseType<ApiResponse<LecturaMasivaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarcarTodasLeidas(CancellationToken ct)
    {
        var ahora = HoraHonduras.Ahora();
        var actualizadas = await MisAvisos()
            .Where(x => x.LeidaEn == null && x.EnviadaEn <= ahora)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeidaEn, ahora), ct);

        return Ok(ApiResponse<LecturaMasivaModel>.Ok(new LecturaMasivaModel
        {
            CantidadActualizada = actualizadas,
            NoLeidas = await MisAvisos().CountAsync(x => x.LeidaEn == null, ct)
        }));
    }

    private IQueryable<Notificacione> MisAvisos()
    {
        var clienteId = User.ClienteId();
        return _db.Notificaciones.Where(x => x.ClienteId == clienteId && !x.Eliminado);
    }
}
