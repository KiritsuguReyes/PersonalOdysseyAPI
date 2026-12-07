using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Empleados.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Models;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Empleados;

[ApiController]
public class EmpleadosController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;
    private readonly PasswordValidate _passwordValidate;

    public EmpleadosController(PersonalOdysseyEntities db, PasswordValidate passwordValidate)
    {
        _db = db;
        _passwordValidate = passwordValidate;
    }

    /// <summary>
    /// Lista perfiles del personal con su rol y estado de la cuenta.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/empleados")]
    [ProducesResponseType<ApiResponse<PaginaModel<EmpleadoAdminModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarEmpleados([FromQuery] FiltroEmpleadosModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Empleados.AsNoTracking().Where(x => !x.Eliminado && !x.Usuario.Eliminado);

        if (filtro.RolId is not null)
            query = query.Where(x => x.RolId == filtro.RolId);

        if (filtro.Activo is not null)
            query = query.Where(x => x.Usuario.Activo == filtro.Activo);

        var q = ReservaReglas.Limpiar(filtro.Q);
        if (q is not null)
        {
            var patron = $"%{q}%";
            query = query.Where(x => EF.Functions.ILike(x.Nombre, patron) || EF.Functions.ILike(x.Usuario.Correo, patron));
        }

        var pagina = await Proyectar(query.OrderBy(x => x.Nombre).ThenBy(x => x.Id)).PaginarAsync(filtro, ct);
        return Ok(ApiResponse<PaginaModel<EmpleadoAdminModel>>.Ok(pagina));
    }

    /// <summary>
    /// Crea una cuenta de empleado y su perfil con un rol de personal en una sola transacción.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/empleados")]
    [ProducesResponseType<ApiResponse<EmpleadoAdminModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearEmpleado(CrearEmpleadoModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var nombre = ReservaReglas.Limpiar(modelo.Nombre);
        var correo = modelo.Correo.Trim().ToLowerInvariant();
        if (nombre is null)
            return UnprocessableEntity(ApiResponse.Error("El nombre es requerido", "DATOS_INVALIDOS"));

        if (!await RolValidoAsync(modelo.RolId!.Value, ct))
            return UnprocessableEntity(ApiResponse.Error("El rol no es válido", "ROL_INVALIDO"));

        var tipoEmpleadoId = await _db.IdCatalogoAsync<TiposUsuario>(CodigosCuenta.TipoEmpleado, ct);

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // El índice único usa lower(correo) e incluye cuentas eliminadas
            var ocupado = await _db.Usuarios.AnyAsync(x => x.Correo.ToLower() == correo, ct);
            if (ocupado)
                return Conflict(ApiResponse.Error("El correo ya está registrado", "CORREO_REGISTRADO"));

            var usuario = new Usuario
            {
                Correo = correo,
                ContrasenaHash = _passwordValidate.Hash(modelo.Contrasena),
                TipoUsuarioId = tipoEmpleadoId,
                Activo = true
            };

            var empleado = new Empleado
            {
                Usuario = usuario,
                Nombre = nombre,
                Telefono = ReservaReglas.Limpiar(modelo.Telefono),
                RolId = modelo.RolId.Value
            };

            _db.Empleados.Add(empleado);
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var detalle = await ConsultarAsync(empleado.Id, ct);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<EmpleadoAdminModel>.Ok(detalle!));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Actualiza perfil, rol o acceso. El acceso se vuelve a comprobar en cada solicitud con token.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/empleados/{empleadoId:int}")]
    [ProducesResponseType<ApiResponse<EmpleadoAdminModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarEmpleado(int empleadoId, ActualizarEmpleadoModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var empleado = await _db.Empleados
                .Include(x => x.Usuario)
                .Include(x => x.Rol)
                .FirstOrDefaultAsync(x => x.Id == empleadoId && !x.Eliminado && !x.Usuario.Eliminado, ct);
            if (empleado is null)
                return NotFound(ApiResponse.Error("Empleado no encontrado", "EMPLEADO_NO_ENCONTRADO"));

            var administradorId = await _db.IdCatalogoAsync<Role>(CodigosCuenta.RolAdministrador, ct);

            if (modelo.RolId is not null && modelo.RolId != empleado.RolId && !await RolValidoAsync(modelo.RolId.Value, ct))
                return UnprocessableEntity(ApiResponse.Error("El rol no es válido", "ROL_INVALIDO"));

            var eraAdministradorActivo = empleado.RolId == administradorId && empleado.Usuario.Activo;
            var seraAdministradorActivo = (modelo.RolId ?? empleado.RolId) == administradorId && (modelo.Activo ?? empleado.Usuario.Activo);

            if (eraAdministradorActivo && !seraAdministradorActivo)
            {
                var otros = await _db.Empleados.CountAsync(x => x.Id != empleadoId && !x.Eliminado && x.RolId == administradorId
                    && x.Usuario.Activo && !x.Usuario.Eliminado, ct);
                if (otros == 0)
                    return Conflict(ApiResponse.Error("El sistema debe conservar al menos un administrador activo", "SIN_ADMINISTRADOR"));
            }

            if (modelo.Nombre is not null)
            {
                var nombre = ReservaReglas.Limpiar(modelo.Nombre);
                if (nombre is null)
                    return UnprocessableEntity(ApiResponse.Error("El nombre no puede quedar vacío", "DATOS_INVALIDOS"));
                empleado.Nombre = nombre;
            }

            if (modelo.Telefono is not null)
                empleado.Telefono = ReservaReglas.Limpiar(modelo.Telefono);

            if (modelo.RolId is not null)
                empleado.RolId = modelo.RolId.Value;

            if (modelo.Activo is not null)
                empleado.Usuario.Activo = modelo.Activo.Value;

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        return Ok(ApiResponse<EmpleadoAdminModel>.Ok((await ConsultarAsync(empleadoId, ct))!));
    }

    private Task<bool> RolValidoAsync(int rolId, CancellationToken ct) =>
        _db.Roles.AnyAsync(x => x.Id == rolId && !x.Eliminado, ct);

    private Task<EmpleadoAdminModel?> ConsultarAsync(int empleadoId, CancellationToken ct) =>
        Proyectar(_db.Empleados.AsNoTracking().Where(x => x.Id == empleadoId && !x.Eliminado)).FirstOrDefaultAsync(ct);

    private static IQueryable<EmpleadoAdminModel> Proyectar(IQueryable<Empleado> query) =>
        query.Select(x => new EmpleadoAdminModel
        {
            EmpleadoId = x.Id,
            UsuarioId = x.UsuarioId,
            Nombre = x.Nombre,
            Correo = x.Usuario.Correo,
            Telefono = x.Telefono,
            RolId = x.RolId,
            RolCodigo = x.Rol.Codigo,
            RolNombre = x.Rol.Nombre,
            Activo = x.Usuario.Activo,
            FechaCreacion = x.FechaCreacion
        });
}
