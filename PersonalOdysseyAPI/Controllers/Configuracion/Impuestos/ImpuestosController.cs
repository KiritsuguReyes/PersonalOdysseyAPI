using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Configuracion.Impuestos.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Configuracion.Impuestos;

[ApiController]
public class ImpuestosController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public ImpuestosController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Edita el porcentaje de referencia para cotizaciones futuras. Los renglones guardados conservan la tasa aplicada.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/impuestos/{impuestoId:int}")]
    [ProducesResponseType<ApiResponse<ImpuestoModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarImpuesto(int impuestoId, ActualizarImpuestoModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var impuesto = await _db.Impuestos.FirstOrDefaultAsync(x => x.Id == impuestoId && !x.Eliminado, ct);
        if (impuesto is null)
            return NotFound(ApiResponse.Error("Impuesto no encontrado", "IMPUESTO_NO_ENCONTRADO"));

        var tasa = modelo.TasaPorcentaje!.Value;
        if (tasa < 0 || tasa > 100 || decimal.Round(tasa, 4) != tasa)
            return UnprocessableEntity(ApiResponse.Error("La tasa debe estar entre 0 y 100 con hasta 4 decimales", "VALOR_INVALIDO"));

        impuesto.TasaPorcentaje = tasa;
        await _db.SaveChangesAsync(ct);

        var guardado = await _db.Impuestos.AsNoTracking()
            .Where(x => x.Id == impuestoId)
            .Select(x => new ImpuestoModel
            {
                ImpuestoId = x.Id,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                TasaPorcentaje = x.TasaPorcentaje,
                FechaModificacion = x.FechaModificacion
            })
            .FirstAsync(ct);

        return Ok(ApiResponse<ImpuestoModel>.Ok(guardado));
    }
}
