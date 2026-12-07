using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Clientes.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Clientes;

[ApiController]
public class ClientesController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public ClientesController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Busca perfiles de cliente y su categoría para atención administrativa.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/clientes")]
    [ProducesResponseType<ApiResponse<PaginaModel<ClienteAdminModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarClientes([FromQuery] FiltroClientesModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Clientes.AsNoTracking().Where(x => !x.Eliminado && !x.Usuario.Eliminado);

        if (filtro.CategoriaId is not null)
            query = query.Where(x => x.CategoriaClienteId == filtro.CategoriaId);

        var q = ReservaReglas.Limpiar(filtro.Q);
        if (q is not null)
        {
            var patron = $"%{q}%";
            query = query.Where(x => EF.Functions.ILike(x.Nombre, patron)
                                     || EF.Functions.ILike(x.Usuario.Correo, patron)
                                     || (x.Telefono != null && EF.Functions.ILike(x.Telefono, patron)));
        }

        var pagina = await Proyectar(query.OrderBy(x => x.Nombre).ThenBy(x => x.Id)).PaginarAsync(filtro, ct);
        return Ok(ApiResponse<PaginaModel<ClienteAdminModel>>.Ok(pagina));
    }

    /// <summary>
    /// Devuelve el perfil administrativo y la categoría actual del cliente.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/clientes/{clienteId:int}")]
    [ProducesResponseType<ApiResponse<ClienteAdminModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerCliente(int clienteId, CancellationToken ct)
    {
        var cliente = await ConsultarAsync(clienteId, ct);
        if (cliente is null)
            return NotFound(ApiResponse.Error("Cliente no encontrado", "CLIENTE_NO_ENCONTRADO"));

        return Ok(ApiResponse<ClienteAdminModel>.Ok(cliente));
    }

    /// <summary>
    /// Asigna una categoría interna desde el catálogo.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/clientes/{clienteId:int}/categoria")]
    [ProducesResponseType<ApiResponse<ClienteAdminModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CambiarCategoriaCliente(int clienteId, CambiarCategoriaClienteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var cliente = await _db.Clientes.FirstOrDefaultAsync(x => x.Id == clienteId && !x.Eliminado, ct);
        if (cliente is null)
            return NotFound(ApiResponse.Error("Cliente no encontrado", "CLIENTE_NO_ENCONTRADO"));

        var categoriaValida = await _db.CategoriasClientes.AnyAsync(x => x.Id == modelo.CategoriaClienteId && !x.Eliminado, ct);
        if (!categoriaValida)
            return UnprocessableEntity(ApiResponse.Error("La categoría no es válida", "CATEGORIA_INVALIDA"));

        cliente.CategoriaClienteId = modelo.CategoriaClienteId!.Value;
        await _db.SaveChangesAsync(ct);

        return Ok(ApiResponse<ClienteAdminModel>.Ok((await ConsultarAsync(clienteId, ct))!));
    }

    private Task<ClienteAdminModel?> ConsultarAsync(int clienteId, CancellationToken ct) =>
        Proyectar(_db.Clientes.AsNoTracking().Where(x => x.Id == clienteId && !x.Eliminado)).FirstOrDefaultAsync(ct);

    private static IQueryable<ClienteAdminModel> Proyectar(IQueryable<Cliente> query) =>
        query.Select(x => new ClienteAdminModel
        {
            ClienteId = x.Id,
            UsuarioId = x.UsuarioId,
            Nombre = x.Nombre,
            Correo = x.Usuario.Correo,
            Telefono = x.Telefono,
            Activo = x.Usuario.Activo,
            CategoriaClienteId = x.CategoriaClienteId,
            CategoriaCodigo = x.CategoriaCliente.Codigo,
            CategoriaNombre = x.CategoriaCliente.Nombre,
            TotalReservas = x.Reservas.Count(r => !r.Eliminado),
            FechaCreacion = x.FechaCreacion
        });
}
