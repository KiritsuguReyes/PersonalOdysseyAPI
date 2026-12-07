using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Catalogos.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Catalogos;

[ApiController]
public class CatalogosController : ControllerBase
{
    /// <summary>Catálogos que el cliente necesita para filtrar y seleccionar.</summary>
    private static readonly HashSet<string> Publicos = new(StringComparer.OrdinalIgnoreCase)
    {
        "medios-transporte", "tipos-alimentacion", "modalidades-reserva", "tipos-opcion-paquete"
    };

    /// <summary>Referencias internas adicionales para el panel de administración.</summary>
    private static readonly HashSet<string> Internos = new(StringComparer.OrdinalIgnoreCase)
    {
        "roles", "categorias-cliente", "estados-reserva", "estados-pago", "estados-salida-transporte", "impuestos",
        "tipos-evento-reserva", "origenes-evento-reserva", "monedas", "tipos-usuario"
    };

    private readonly PersonalOdysseyEntities _db;

    public CatalogosController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Devuelve opciones de filtro y selección para el cliente, según una lista permitida.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogos/{codigo}")]
    [ProducesResponseType<ApiResponse<List<CatalogoItemModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerCatalogoPublico(string codigo, CancellationToken ct)
    {
        codigo = codigo.Trim().ToLowerInvariant();
        if (!Publicos.Contains(codigo))
            return NotFound(ApiResponse.Error("El catálogo no está publicado", "CATALOGO_NO_PUBLICADO"));

        return Ok(ApiResponse<List<CatalogoItemModel>>.Ok(await ConsultarAsync(codigo, ct)));
    }

    /// <summary>
    /// Entrega roles, categorías, estados, impuestos y demás referencias internas permitidas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/catalogos/{codigo}")]
    [ProducesResponseType<ApiResponse<List<CatalogoItemModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerCatalogoAdmin(string codigo, CancellationToken ct)
    {
        codigo = codigo.Trim().ToLowerInvariant();
        if (!Publicos.Contains(codigo) && !Internos.Contains(codigo))
            return NotFound(ApiResponse.Error("El código está fuera de la lista de catálogos", "CATALOGO_NO_ENCONTRADO"));

        return Ok(ApiResponse<List<CatalogoItemModel>>.Ok(await ConsultarAsync(codigo, ct)));
    }

    private Task<List<CatalogoItemModel>> ConsultarAsync(string codigo, CancellationToken ct) => codigo switch
    {
        "medios-transporte" => Listar<MediosTransporte>(ct),
        "tipos-alimentacion" => Listar<TiposAlimentacion>(ct),
        "modalidades-reserva" => Listar<ModalidadesReserva>(ct),
        "tipos-opcion-paquete" => Listar<TiposOpcionPaquete>(ct),
        "roles" => Listar<Role>(ct),
        "categorias-cliente" => Listar<CategoriasCliente>(ct),
        "estados-reserva" => Listar<EstadosReserva>(ct),
        "estados-pago" => Listar<EstadosPago>(ct),
        "estados-salida-transporte" => Listar<EstadosSalidaTransporte>(ct),
        "tipos-evento-reserva" => Listar<TiposEventoReserva>(ct),
        "origenes-evento-reserva" => Listar<OrigenesEventoReserva>(ct),
        "monedas" => Listar<Moneda>(ct),
        "tipos-usuario" => Listar<TiposUsuario>(ct),
        "impuestos" => _db.Impuestos.AsNoTracking()
            .Where(x => !x.Eliminado)
            .OrderBy(x => x.Id)
            .Select(x => new CatalogoItemModel { Id = x.Id, Codigo = x.Codigo, Nombre = x.Nombre, TasaPorcentaje = x.TasaPorcentaje })
            .ToListAsync(ct),
        _ => Task.FromResult(new List<CatalogoItemModel>())
    };

    private Task<List<CatalogoItemModel>> Listar<T>(CancellationToken ct) where T : class, ICatalogoCodigo =>
        _db.Set<T>().AsNoTracking()
            .Where(x => !x.Eliminado)
            .OrderBy(x => x.Id)
            .Select(x => new CatalogoItemModel { Id = x.Id, Codigo = x.Codigo, Nombre = x.Nombre })
            .ToListAsync(ct);
}
