using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Paquetes.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Paquetes;

[ApiController]
public class PaquetesController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public PaquetesController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista fichas publicadas y borradores con datos breves para editar.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/paquetes")]
    [ProducesResponseType<ApiResponse<PaginaModel<PaqueteResumenModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPaquetesAdmin([FromQuery] FiltroPaquetesAdminModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Paquetes.AsNoTracking().Where(x => !x.Eliminado);

        if (filtro.DestinoId is not null)
            query = query.Where(x => x.DestinoId == filtro.DestinoId);

        if (filtro.Publicado is not null)
            query = query.Where(x => x.Publicado == filtro.Publicado);

        var q = ReservaReglas.Limpiar(filtro.Q);
        if (q is not null)
        {
            var patron = $"%{q}%";
            query = query.Where(x => EF.Functions.ILike(x.Nombre, patron));
        }

        var pagina = await query
            .OrderBy(x => x.Nombre).ThenBy(x => x.Id)
            .Select(x => new PaqueteResumenModel
            {
                PaqueteId = x.Id,
                DestinoId = x.DestinoId,
                DestinoNombre = x.Destino.Nombre,
                Nombre = x.Nombre,
                NochesBase = x.NochesBase,
                Personalizable = x.Personalizable,
                Publicado = x.Publicado,
                SalidasPublicadas = x.SalidasPaquetes.Count(s => s.Publicada && !s.Eliminado),
                FechaCreacion = x.FechaCreacion
            })
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<PaqueteResumenModel>>.Ok(pagina));
    }

    /// <summary>
    /// Devuelve la ficha editable del paquete y su configuración de publicación.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/paquetes/{paqueteId:int}")]
    [ProducesResponseType<ApiResponse<PaqueteDetalleModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPaqueteAdmin(int paqueteId, CancellationToken ct)
    {
        var paquete = await ConsultarDetalleAsync(paqueteId, ct);
        if (paquete is null)
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        return Ok(ApiResponse<PaqueteDetalleModel>.Ok(paquete));
    }

    /// <summary>
    /// Crea la ficha como borrador y guarda si permite personalización.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/paquetes")]
    [ProducesResponseType<ApiResponse<PaqueteDetalleModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearPaquete(CrearPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var nombre = ReservaReglas.Limpiar(modelo.Nombre);
        if (nombre is null)
            return UnprocessableEntity(ApiResponse.Error("El nombre es requerido", "DATOS_INCONSISTENTES"));

        if (!await DestinoValidoAsync(modelo.DestinoId, ct))
            return UnprocessableEntity(ApiResponse.Error("El destino no existe o está inactivo", "DESTINO_INVALIDO"));

        var paquete = new Paquete
        {
            DestinoId = modelo.DestinoId,
            Nombre = nombre,
            Descripcion = ReservaReglas.Limpiar(modelo.Descripcion),
            NochesBase = modelo.NochesBase,
            Personalizable = modelo.Personalizable,
            Publicado = false
        };

        _db.Paquetes.Add(paquete);
        await _db.SaveChangesAsync(ct);

        var detalle = await ConsultarDetalleAsync(paquete.Id, ct);
        return Created($"/api/admin/paquetes/{paquete.Id}", ApiResponse<PaqueteDetalleModel>.Ok(detalle!));
    }

    /// <summary>
    /// Edita la ficha del catálogo para futuras ventas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/paquetes/{paqueteId:int}")]
    [ProducesResponseType<ApiResponse<PaqueteDetalleModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarPaquete(int paqueteId, ActualizarPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var paquete = await _db.Paquetes.FirstOrDefaultAsync(x => x.Id == paqueteId && !x.Eliminado, ct);
        if (paquete is null)
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        if (modelo.DestinoId is not null && modelo.DestinoId != paquete.DestinoId)
        {
            if (!await DestinoValidoAsync(modelo.DestinoId.Value, ct))
                return UnprocessableEntity(ApiResponse.Error("El destino no existe o está inactivo", "DESTINO_INVALIDO"));

            var tieneSalidas = await _db.SalidasPaquetes.AnyAsync(x => x.PaqueteId == paqueteId && !x.Eliminado, ct);
            if (tieneSalidas)
                return UnprocessableEntity(ApiResponse.Error(
                    "No se puede cambiar el destino de un paquete que ya tiene salidas", "DATOS_INCONSISTENTES"));

            paquete.DestinoId = modelo.DestinoId.Value;
        }

        if (modelo.Nombre is not null)
        {
            var nombre = ReservaReglas.Limpiar(modelo.Nombre);
            if (nombre is null)
                return UnprocessableEntity(ApiResponse.Error("El nombre no puede quedar vacío", "DATOS_INCONSISTENTES"));
            paquete.Nombre = nombre;
        }

        if (modelo.Descripcion is not null)
            paquete.Descripcion = ReservaReglas.Limpiar(modelo.Descripcion);

        if (modelo.NochesBase is not null)
            paquete.NochesBase = modelo.NochesBase.Value;

        if (modelo.Personalizable is not null)
        {
            // Si se desactiva la personalización, las opciones de sus salidas dejan de venderse
            if (paquete.Personalizable && modelo.Personalizable == false)
            {
                var opciones = await _db.OpcionesPaquetes
                    .Where(x => x.SalidaPaquete.PaqueteId == paqueteId && x.Activa && !x.Eliminado)
                    .ToListAsync(ct);
                foreach (var opcion in opciones)
                    opcion.Activa = false;
            }

            paquete.Personalizable = modelo.Personalizable.Value;
        }

        await _db.SaveChangesAsync(ct);

        var detalle = await ConsultarDetalleAsync(paquete.Id, ct);
        return Ok(ApiResponse<PaqueteDetalleModel>.Ok(detalle!));
    }

    /// <summary>
    /// Publica u oculta la ficha. Para publicarla exige al menos una salida vendible.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/paquetes/{paqueteId:int}/publicacion")]
    [ProducesResponseType<ApiResponse<PublicacionPaqueteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PublicarPaquete(int paqueteId, PublicarPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var paquete = await _db.Paquetes.FirstOrDefaultAsync(x => x.Id == paqueteId && !x.Eliminado, ct);
        if (paquete is null)
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        var vendibles = await ContarSalidasVendiblesAsync(paqueteId, ct);

        if (modelo.Publicado == true)
        {
            var destinoActivo = await DestinoValidoAsync(paquete.DestinoId, ct);
            if (vendibles == 0 || !destinoActivo)
                return Conflict(ApiResponse.Error(
                    "El paquete necesita al menos una salida publicada con servicios vendibles", "SIN_SALIDA_LISTA"));
        }

        paquete.Publicado = modelo.Publicado!.Value;
        await _db.SaveChangesAsync(ct);

        return Ok(ApiResponse<PublicacionPaqueteModel>.Ok(new PublicacionPaqueteModel
        {
            PaqueteId = paquete.Id,
            Publicado = paquete.Publicado,
            SalidasVendibles = vendibles
        }));
    }

    private async Task<int> ContarSalidasVendiblesAsync(int paqueteId, CancellationToken ct)
    {
        var ahora = HoraHonduras.Ahora();
        var hoy = ahora.Date;
        var programadaId = await _db.IdCatalogoAsync<EstadosSalidaTransporte>(EstadosSalidaCodigo.Programada, ct);

        return await _db.SalidasPaquetes.AsNoTracking()
            .Where(x => x.PaqueteId == paqueteId && x.Publicada && !x.Eliminado && x.Entrada >= hoy
                        && x.PlanHotel.Activo && !x.PlanHotel.Eliminado
                        && x.PlanHotel.Hotel.Activo && !x.PlanHotel.Hotel.Eliminado
                        && x.TransporteIda.EstadoSalidaTransporteId == programadaId && !x.TransporteIda.Eliminado
                        && x.TransporteIda.SaleEn > ahora
                        && x.TransporteVuelta.EstadoSalidaTransporteId == programadaId && !x.TransporteVuelta.Eliminado)
            .CountAsync(ct);
    }

    private Task<bool> DestinoValidoAsync(int destinoId, CancellationToken ct) =>
        _db.Destinos.AnyAsync(x => x.Id == destinoId && x.Activo && !x.Eliminado, ct);

    private Task<PaqueteDetalleModel?> ConsultarDetalleAsync(int paqueteId, CancellationToken ct) =>
        _db.Paquetes.AsNoTracking()
            .Where(x => x.Id == paqueteId && !x.Eliminado)
            .Select(x => new PaqueteDetalleModel
            {
                PaqueteId = x.Id,
                DestinoId = x.DestinoId,
                DestinoNombre = x.Destino.Nombre,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                NochesBase = x.NochesBase,
                Personalizable = x.Personalizable,
                Publicado = x.Publicado,
                TotalSalidas = x.SalidasPaquetes.Count(s => !s.Eliminado),
                SalidasPublicadas = x.SalidasPaquetes.Count(s => s.Publicada && !s.Eliminado),
                TotalImagenes = x.ImagenesPaquetes.Count(i => !i.Eliminado),
                FechaCreacion = x.FechaCreacion,
                FechaModificacion = x.FechaModificacion
            })
            .FirstOrDefaultAsync(ct);
}
