using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.DTO;
using PersonalOdysseyAPI.Security.Environments;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Models;

namespace PersonalOdysseyAPI.Security;

[ApiController]
public class AuthController : ControllerBase
{
    private const string GrantPassword = "password";
    private const string GrantRefreshToken = "refresh_token";
    private const string SesionPorDefecto = "web";
    private const string CredencialesInvalidas = "Usuario o contraseña incorrectos";

    private readonly PersonalOdysseyEntities _db;
    private readonly PasswordValidate _passwordValidate;
    private readonly TokenClaims _tokenClaims;
    private readonly TokenGenerator _tokenGenerator;

    public AuthController(
        PersonalOdysseyEntities db,
        PasswordValidate passwordValidate,
        TokenClaims tokenClaims,
        TokenGenerator tokenGenerator)
    {
        _db = db;
        _passwordValidate = passwordValidate;
        _tokenClaims = tokenClaims;
        _tokenGenerator = tokenGenerator;
    }

    /// <summary>
    /// Inicia sesión (grant_type=password) o renueva los tokens (grant_type=refresh_token).
    /// </summary>
    [AllowAnonymous]
    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(typeof(AuthClaimsResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Token([FromForm] AuthTokenRequestDto request, CancellationToken cancellationToken)
    {
        if (request.GrantType == GrantPassword)
            return await IniciarSesion(request, cancellationToken);

        if (request.GrantType == GrantRefreshToken)
            return await RenovarToken(request, cancellationToken);

        return BadRequest(new { error_description = "Credenciales o refreshToken no valido" });
    }

    /// <summary>
    /// Devuelve los claims del token con el que se hace la petición.
    /// </summary>
    [Authorize]
    [HttpGet("api/getUser")]
    [ProducesResponseType(typeof(AuthClaimsListDto), StatusCodes.Status200OK)]
    public IActionResult GetClaims()
    {
        var claims = User.Claims.Select(x => new AuthClaimDetailListDto
        {
            Type = x.Type,
            Value = x.Value
        }).ToList();

        var expirate = long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Exp), out var exp) ? exp : 0;

        return Ok(new AuthClaimsListDto
        {
            Claims = claims,
            Expirate = expirate
        });
    }

    /// <summary>
    /// Crea una cuenta de cliente con su perfil (categoría Normal) en una sola transacción.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("api/auth/registro")]
    [ProducesResponseType<ApiResponse<PerfilDto>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> RegistrarCliente(RegistroClienteDto modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var correo = modelo.Correo.Trim().ToLowerInvariant();
        if (await _db.Usuarios.AnyAsync(x => x.Correo.ToLower() == correo, ct))
            return Conflict(ApiResponse.Error("El correo ya está registrado", "CORREO_REGISTRADO"));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var usuario = new Usuario
            {
                Correo = correo,
                ContrasenaHash = _passwordValidate.Hash(modelo.Contrasena),
                TipoUsuarioId = await _db.IdCatalogoAsync<TiposUsuario>(CodigosCuenta.TipoCliente, ct),
                Activo = true
            };

            var cliente = new Cliente
            {
                Usuario = usuario,
                Nombre = modelo.Nombre.Trim(),
                Telefono = ReservaReglas.Limpiar(modelo.Telefono),
                CategoriaClienteId = await _db.IdCatalogoAsync<CategoriasCliente>(CategoriasClienteCodigo.Normal, ct)
            };

            _db.Clientes.Add(cliente);
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var perfil = await ConsultarPerfilAsync(usuario.Id, ct);
            return Created("/api/auth/me", ApiResponse<PerfilDto>.Ok(perfil!, "Cuenta creada"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Devuelve la cuenta y el perfil autenticados, con los permisos para armar el menú.
    /// </summary>
    [Authorize]
    [HttpGet("api/auth/me")]
    [ProducesResponseType<ApiResponse<PerfilDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerMiPerfil(CancellationToken ct)
    {
        var perfil = await ConsultarPerfilAsync(User.UsuarioId(), ct);
        if (perfil is null)
            return NotFound(ApiResponse.Error("Cuenta no encontrada", "CUENTA_NO_ENCONTRADA"));

        return Ok(ApiResponse<PerfilDto>.Ok(perfil));
    }

    /// <summary>
    /// Actualiza nombre o teléfono del perfil propio.
    /// </summary>
    [Authorize]
    [HttpPatch("api/auth/me")]
    [ProducesResponseType<ApiResponse<PerfilDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarMiPerfil(ActualizarPerfilDto modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (modelo.Nombre is not null && string.IsNullOrWhiteSpace(modelo.Nombre))
            return BadRequest(ApiResponse.Error("El nombre no puede quedar vacío", "NOMBRE_REQUERIDO"));

        var usuarioId = User.UsuarioId();
        var cliente = await _db.Clientes.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId && !x.Eliminado, ct);
        var empleado = cliente is null
            ? await _db.Empleados.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId && !x.Eliminado, ct)
            : null;

        if (cliente is null && empleado is null)
            return NotFound(ApiResponse.Error("Perfil no encontrado", "PERFIL_NO_ENCONTRADO"));

        var nombre = ReservaReglas.Limpiar(modelo.Nombre);
        var telefono = modelo.Telefono is null ? null : ReservaReglas.Limpiar(modelo.Telefono);

        if (cliente is not null)
        {
            if (nombre is not null) cliente.Nombre = nombre;
            if (modelo.Telefono is not null) cliente.Telefono = telefono;
        }
        else
        {
            if (nombre is not null) empleado!.Nombre = nombre;
            if (modelo.Telefono is not null) empleado!.Telefono = telefono;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ApiResponse<PerfilDto>.Ok((await ConsultarPerfilAsync(usuarioId, ct))!, "Perfil actualizado"));
    }

    /// <summary>
    /// Cambia la contraseña propia. Los tokens vigentes siguen sirviendo hasta vencer; iniciá sesión de nuevo.
    /// </summary>
    [Authorize]
    [HttpPut("api/auth/me/contrasena")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaDto modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var usuarioId = User.UsuarioId();
        var usuario = await _db.Usuarios.FirstOrDefaultAsync(x => x.Id == usuarioId && x.Activo && !x.Eliminado, ct);
        if (usuario is null)
            return NotFound(ApiResponse.Error("Cuenta no encontrada", "CUENTA_NO_ENCONTRADA"));

        if (!_passwordValidate.IsValid(modelo.ContrasenaActual, usuario.ContrasenaHash))
            return BadRequest(ApiResponse.Error("La contraseña actual es incorrecta", "CONTRASENA_INCORRECTA"));

        if (modelo.ContrasenaActual == modelo.ContrasenaNueva)
            return BadRequest(ApiResponse.Error("La contraseña nueva debe ser distinta de la actual", "CONTRASENA_REPETIDA"));

        usuario.ContrasenaHash = _passwordValidate.Hash(modelo.ContrasenaNueva);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<PerfilDto?> ConsultarPerfilAsync(int usuarioId, CancellationToken ct)
    {
        var perfil = await _db.Usuarios.AsNoTracking()
            .Where(x => x.Id == usuarioId && !x.Eliminado)
            .Select(x => new PerfilDto
            {
                UsuarioId = x.Id,
                Correo = x.Correo,
                TipoUsuario = x.TipoUsuario.Codigo,
                Nombre = x.ClienteUsuario != null && !x.ClienteUsuario.Eliminado ? x.ClienteUsuario.Nombre
                    : x.EmpleadoUsuario != null && !x.EmpleadoUsuario.Eliminado ? x.EmpleadoUsuario.Nombre : string.Empty,
                Telefono = x.ClienteUsuario != null && !x.ClienteUsuario.Eliminado ? x.ClienteUsuario.Telefono
                    : x.EmpleadoUsuario != null && !x.EmpleadoUsuario.Eliminado ? x.EmpleadoUsuario.Telefono : null,
                ClienteId = x.ClienteUsuario != null && !x.ClienteUsuario.Eliminado ? x.ClienteUsuario.Id : null,
                Categoria = x.ClienteUsuario != null && !x.ClienteUsuario.Eliminado ? x.ClienteUsuario.CategoriaCliente.Nombre : null,
                EmpleadoId = x.EmpleadoUsuario != null && !x.EmpleadoUsuario.Eliminado ? x.EmpleadoUsuario.Id : null,
                Rol = x.EmpleadoUsuario != null && !x.EmpleadoUsuario.Eliminado ? x.EmpleadoUsuario.Rol.Codigo : null,
                RolNombre = x.EmpleadoUsuario != null && !x.EmpleadoUsuario.Eliminado ? x.EmpleadoUsuario.Rol.Nombre : null
            })
            .FirstOrDefaultAsync(ct);

        if (perfil is null)
            return null;

        if (perfil.ClienteId is not null)
            perfil.Permisos.Add("cliente");
        if (perfil.Rol is CodigosCuenta.RolAgenteReservas or CodigosCuenta.RolAdministrador)
            perfil.Permisos.Add("personal");
        if (perfil.Rol == CodigosCuenta.RolAdministrador)
            perfil.Permisos.Add("admin");

        return perfil;
    }

    private async Task<IActionResult> IniciarSesion(AuthTokenRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
            return BadRequest(new { error_description = "Correo y contraseña son requeridos" });

        var correo = request.Username.Trim().ToLower();

        var usuario = await UsuariosConPerfil()
            .FirstOrDefaultAsync(x => x.Correo.ToLower() == correo, cancellationToken);

        if (usuario == null)
            return BadRequest(new { error_description = CredencialesInvalidas });

        if (!_passwordValidate.IsValid(password: request.Password, passwordDb: usuario.ContrasenaHash))
            return BadRequest(new { error_description = CredencialesInvalidas });

        var errorCuenta = ValidarCuenta(usuario);
        if (errorCuenta != null)
            return BadRequest(new { error_description = errorCuenta });

        var sesionType = string.IsNullOrWhiteSpace(request.ClientId) ? SesionPorDefecto : request.ClientId.Trim();

        return Ok(GenerarTokens(usuario, sesionType, GenerarId()));
    }

    private async Task<IActionResult> RenovarToken(AuthTokenRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return BadRequest(new { error_description = "refresh token no valido" });

        var principal = ValidarRefreshToken(request.RefreshToken);
        if (principal == null)
            return BadRequest(new { error_description = "refresh token no valido" });

        if (!int.TryParse(principal.FindFirstValue(AuthClaimTypes.UsuarioId), out var usuarioId))
            return BadRequest(new { error_description = "refresh token no valido" });

        // Se vuelve a leer la cuenta para que un usuario desactivado o con otro rol no conserve el acceso anterior
        var usuario = await UsuariosConPerfil()
            .FirstOrDefaultAsync(x => x.Id == usuarioId, cancellationToken);

        if (usuario == null)
            return BadRequest(new { error_description = "refresh token no valido" });

        var errorCuenta = ValidarCuenta(usuario);
        if (errorCuenta != null)
            return BadRequest(new { error_description = errorCuenta });

        var sesionType = principal.FindFirstValue(AuthClaimTypes.SessionType) ?? SesionPorDefecto;
        var sesionId = principal.FindFirstValue(AuthClaimTypes.IdSesion) ?? GenerarId();

        return Ok(GenerarTokens(usuario, sesionType, sesionId));
    }

    private IQueryable<Usuario> UsuariosConPerfil()
    {
        return _db.Usuarios
            .Include(x => x.TipoUsuario)
            .Include(x => x.ClienteUsuario)
            .Include(x => x.EmpleadoUsuario)
                .ThenInclude(x => x!.Rol)
            .Where(x => !x.Eliminado)
            .AsNoTracking();
    }

    private static string? ValidarCuenta(Usuario usuario)
    {
        if (!usuario.Activo)
            return "La cuenta está desactivada";

        var esCliente = usuario.TipoUsuario.Codigo == CodigosCuenta.TipoCliente;
        if (esCliente && (usuario.ClienteUsuario == null || usuario.ClienteUsuario.Eliminado))
            return "La cuenta no tiene un perfil de cliente activo";

        var esEmpleado = usuario.TipoUsuario.Codigo == CodigosCuenta.TipoEmpleado;
        if (esEmpleado && (usuario.EmpleadoUsuario == null || usuario.EmpleadoUsuario.Eliminado))
            return "La cuenta no tiene un perfil de empleado activo";

        if (!esCliente && !esEmpleado)
            return "Tipo de cuenta no soportado";

        return null;
    }

    private AuthClaimsResponseDto GenerarTokens(Usuario usuario, string sesionType, string sesionId)
    {
        var claims = _tokenClaims.CreateClaims(usuario, sesionType, sesionId);

        var tokenJwtModel = _tokenClaims.AddClaims(claims, AuthConfigEnv.DuracionAccessTokenDias, TokenClaims.TipoAcceso);
        var refreshJwtModel = _tokenClaims.AddClaims(claims, AuthConfigEnv.DuracionRefreshTokenDias, TokenClaims.TipoRefresh);

        return new AuthClaimsResponseDto
        {
            AccessToken = _tokenGenerator.Generate(tokenJwtModel),
            ExpiresIn = (int)tokenJwtModel.ExpireTime.TotalSeconds,
            RefreshToken = _tokenGenerator.Generate(refreshJwtModel),
            TokenType = "bearer",
            Error = false
        };
    }

    private static ClaimsPrincipal? ValidarRefreshToken(string refreshToken)
    {
        try
        {
            var principal = new JwtSecurityTokenHandler { MapInboundClaims = false }
                .ValidateToken(refreshToken, AuthConfigEnv.CrearParametrosValidacion(), out _);

            if (principal.FindFirstValue(AuthClaimTypes.TipoToken) != TokenClaims.TipoRefresh)
                return null;

            return principal;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    private static string GenerarId()
    {
        const string caracteres = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        return RandomNumberGenerator.GetString(caracteres, 10);
    }
}
