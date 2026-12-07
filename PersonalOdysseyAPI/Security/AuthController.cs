using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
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
    public async Task<IActionResult> SignIn([FromForm] AuthTokenRequestDto request, CancellationToken cancellationToken)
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
