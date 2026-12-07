using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.ImagenesPaquete.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;
using ImagenEntidad = PersonalOdysseyAPI.DB.PersonalOdysseyEntities.ImagenesPaquete;

namespace PersonalOdysseyAPI.Controllers.ImagenesPaquete;

[ApiController]
public class ImagenesPaqueteController : ControllerBase
{
    private const long TamanoMaximo = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> TiposPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };

    private readonly PersonalOdysseyEntities _db;
    private readonly IWebHostEnvironment _environment;

    public ImagenesPaqueteController(PersonalOdysseyEntities db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    /// <summary>
    /// Lista las imágenes activas en su orden de presentación.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/paquetes/{paqueteId:int}/imagenes")]
    [ProducesResponseType<ApiResponse<List<ImagenPaqueteModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarImagenesPaquete(int paqueteId, CancellationToken ct)
    {
        if (!await PaqueteExisteAsync(paqueteId, ct))
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        return Ok(ApiResponse<List<ImagenPaqueteModel>>.Ok(await ListarAsync(paqueteId, ct)));
    }

    /// <summary>
    /// Carga el archivo en almacenamiento y guarda su referencia. La imagen queda al final del carrusel.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/paquetes/{paqueteId:int}/imagenes")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 8 * 1024 * 1024)]
    [ProducesResponseType<ApiResponse<ImagenPaqueteModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> AgregarImagenPaquete(int paqueteId, [FromForm] AgregarImagenPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await PaqueteExisteAsync(paqueteId, ct))
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        var archivo = modelo.Archivo!;
        if (archivo.Length > TamanoMaximo)
            return StatusCode(StatusCodes.Status413PayloadTooLarge,
                ApiResponse.Error("La imagen supera el límite de 5 MB", "ARCHIVO_DEMASIADO_GRANDE"));

        if (archivo.Length == 0 || !TiposPermitidos.TryGetValue(archivo.ContentType, out var extension))
            return UnprocessableEntity(ApiResponse.Error("Solo se admiten imágenes JPG, PNG o WEBP", "TIPO_ARCHIVO_INVALIDO"));

        var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
        var carpeta = Path.Combine(RaizWeb(), "uploads", "paquetes", paqueteId.ToString());
        Directory.CreateDirectory(carpeta);
        var rutaFisica = Path.Combine(carpeta, nombreArchivo);

        await using (var destino = System.IO.File.Create(rutaFisica))
            await archivo.CopyToAsync(destino, ct);

        try
        {
            var siguiente = await _db.ImagenesPaquetes
                .Where(x => x.PaqueteId == paqueteId && !x.Eliminado)
                .MaxAsync(x => (int?)x.Orden, ct) ?? 0;

            var imagen = new ImagenEntidad
            {
                PaqueteId = paqueteId,
                ReferenciaArchivo = $"/uploads/paquetes/{paqueteId}/{nombreArchivo}",
                TextoAlternativo = ReservaReglas.Limpiar(modelo.TextoAlternativo),
                Orden = siguiente + 1
            };

            _db.ImagenesPaquetes.Add(imagen);
            await _db.SaveChangesAsync(ct);

            return StatusCode(StatusCodes.Status201Created, ApiResponse<ImagenPaqueteModel>.Ok(Mapear(imagen)));
        }
        catch
        {
            // Sin registro en la base el archivo queda huérfano: se borra
            System.IO.File.Delete(rutaFisica);
            throw;
        }
    }

    /// <summary>
    /// Actualiza el texto alternativo de una imagen activa del paquete.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/paquetes/{paqueteId:int}/imagenes/{imagenId:int}")]
    [ProducesResponseType<ApiResponse<ImagenPaqueteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> EditarImagenPaquete(int paqueteId, int imagenId, EditarImagenPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var imagen = await _db.ImagenesPaquetes
            .FirstOrDefaultAsync(x => x.Id == imagenId && x.PaqueteId == paqueteId && !x.Eliminado && !x.Paquete.Eliminado, ct);
        if (imagen is null)
            return NotFound(ApiResponse.Error("La imagen no corresponde al paquete", "IMAGEN_NO_ENCONTRADA"));

        imagen.TextoAlternativo = ReservaReglas.Limpiar(modelo.TextoAlternativo);
        await _db.SaveChangesAsync(ct);

        return Ok(ApiResponse<ImagenPaqueteModel>.Ok(Mapear(imagen)));
    }

    /// <summary>
    /// Reordena las imágenes activas en una transacción para conservar posiciones únicas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/paquetes/{paqueteId:int}/imagenes/orden")]
    [ProducesResponseType<ApiResponse<List<ImagenPaqueteModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> OrdenarImagenesPaquete(int paqueteId, OrdenarImagenesPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await PaqueteExisteAsync(paqueteId, ct))
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var imagenes = await _db.ImagenesPaquetes
                .Where(x => x.PaqueteId == paqueteId && !x.Eliminado)
                .ToListAsync(ct);

            var pedidos = modelo.ImagenIds;
            var actuales = imagenes.Select(x => x.Id).ToHashSet();
            if (pedidos.Count != pedidos.Distinct().Count() || pedidos.Count != actuales.Count || !actuales.SetEquals(pedidos))
                return UnprocessableEntity(ApiResponse.Error(
                    "La lista debe incluir exactamente una vez cada imagen activa del paquete", "ORDEN_INCOMPLETO"));

            await ReordenarAsync(imagenes, pedidos, ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        return Ok(ApiResponse<List<ImagenPaqueteModel>>.Ok(await ListarAsync(paqueteId, ct)));
    }

    /// <summary>
    /// Hace un borrado lógico y retira la imagen del carrusel; las demás se reordenan sin huecos.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpDelete("api/admin/paquetes/{paqueteId:int}/imagenes/{imagenId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EliminarImagenPaquete(int paqueteId, int imagenId, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var imagenes = await _db.ImagenesPaquetes
                .Where(x => x.PaqueteId == paqueteId && !x.Eliminado && !x.Paquete.Eliminado)
                .ToListAsync(ct);

            var imagen = imagenes.FirstOrDefault(x => x.Id == imagenId);
            if (imagen is null)
                return NotFound(ApiResponse.Error("La imagen no pertenece al paquete", "IMAGEN_NO_ENCONTRADA"));

            // El índice único (paquete_id, orden) incluye las filas eliminadas: la eliminada libera su posición con un valor negativo propio
            imagen.Eliminado = true;
            imagen.Orden = -imagen.Id;

            var restantes = imagenes.Where(x => x.Id != imagenId).OrderBy(x => x.Orden).Select(x => x.Id).ToList();
            await ReordenarAsync(imagenes.Where(x => x.Id != imagenId).ToList(), restantes, ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        return NoContent();
    }

    /// <summary>
    /// Asigna 1..n en dos fases (posiciones temporales negativas y luego las finales) para no chocar con el índice único.
    /// Guarda también cualquier otro cambio pendiente del contexto.
    /// </summary>
    private async Task ReordenarAsync(List<ImagenEntidad> imagenes, List<int> orden, CancellationToken ct)
    {
        var porId = imagenes.ToDictionary(x => x.Id);

        foreach (var imagen in imagenes)
            imagen.Orden = -1_000_000 - imagen.Id;
        await _db.SaveChangesAsync(ct);

        for (var i = 0; i < orden.Count; i++)
            porId[orden[i]].Orden = i + 1;
        await _db.SaveChangesAsync(ct);
    }

    private Task<List<ImagenPaqueteModel>> ListarAsync(int paqueteId, CancellationToken ct) =>
        _db.ImagenesPaquetes.AsNoTracking()
            .Where(x => x.PaqueteId == paqueteId && !x.Eliminado)
            .OrderBy(x => x.Orden)
            .Select(x => new ImagenPaqueteModel
            {
                ImagenId = x.Id,
                PaqueteId = x.PaqueteId,
                ReferenciaArchivo = x.ReferenciaArchivo,
                TextoAlternativo = x.TextoAlternativo,
                Orden = x.Orden
            })
            .ToListAsync(ct);

    private Task<bool> PaqueteExisteAsync(int paqueteId, CancellationToken ct) =>
        _db.Paquetes.AnyAsync(x => x.Id == paqueteId && !x.Eliminado, ct);

    private string RaizWeb() => _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

    private static ImagenPaqueteModel Mapear(ImagenEntidad x) => new()
    {
        ImagenId = x.Id,
        PaqueteId = x.PaqueteId,
        ReferenciaArchivo = x.ReferenciaArchivo,
        TextoAlternativo = x.TextoAlternativo,
        Orden = x.Orden
    };
}
