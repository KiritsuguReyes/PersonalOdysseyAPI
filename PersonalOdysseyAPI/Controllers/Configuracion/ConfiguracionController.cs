using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Configuracion.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Configuracion;

[ApiController]
public class ConfiguracionController : ControllerBase
{
    /// <summary>Claves que el panel puede editar, con su descripción.</summary>
    private static readonly Dictionary<string, string> ClavesEditables = new()
    {
        [ClavesConfiguracion.PlazoAprobacionMinutos] = "Minutos que tiene la agencia para decidir una solicitud (5 a 10080)",
        [ClavesConfiguracion.TerminosCondiciones] = "Términos y condiciones que acepta el cliente al reservar",
        [ClavesConfiguracion.PoliticaCancelacion] = "Política de cancelación que se muestra al cliente",
        [ClavesConfiguracion.CorreoContacto] = "Correo de contacto de la agencia",
        [ClavesConfiguracion.TelefonoContacto] = "Teléfono de contacto de la agencia"
    };

    private readonly PersonalOdysseyEntities _db;

    public ConfiguracionController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Entrega contacto, términos y política de cancelación, y el token de términos usado al reservar.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/configuracion/publica")]
    [ProducesResponseType<ApiResponse<ConfiguracionPublicaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerConfiguracionPublica(CancellationToken ct)
    {
        var valores = await LeerValoresAsync(ct);
        var terminos = valores.GetValueOrDefault(ClavesConfiguracion.TerminosCondiciones) ?? string.Empty;
        var politica = valores.GetValueOrDefault(ClavesConfiguracion.PoliticaCancelacion) ?? string.Empty;

        return Ok(ApiResponse<ConfiguracionPublicaModel>.Ok(new ConfiguracionPublicaModel
        {
            TerminosCondiciones = terminos,
            PoliticaCancelacion = politica,
            CorreoContacto = ReservaReglas.Limpiar(valores.GetValueOrDefault(ClavesConfiguracion.CorreoContacto)),
            TelefonoContacto = ReservaReglas.Limpiar(valores.GetValueOrDefault(ClavesConfiguracion.TelefonoContacto)),
            TokenTerminos = TerminosToken.Emitir(terminos, politica),
            TokenTerminosExpira = HoraHonduras.Ahora().Add(TerminosToken.Vigencia)
        }));
    }

    /// <summary>
    /// Muestra las claves editables y su fecha de actualización para el panel.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/configuraciones")]
    [ProducesResponseType<ApiResponse<List<ConfiguracionAdminModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarConfiguraciones(CancellationToken ct)
    {
        var claves = ClavesEditables.Keys.ToList();
        var filas = await _db.Configuraciones.AsNoTracking()
            .Where(x => claves.Contains(x.Clave) && !x.Eliminado)
            .ToListAsync(ct);

        var resultado = ClavesEditables.Select(x =>
        {
            var fila = filas.FirstOrDefault(f => f.Clave == x.Key);
            return new ConfiguracionAdminModel
            {
                Clave = x.Key,
                Valor = fila?.Valor ?? string.Empty,
                Descripcion = x.Value,
                FechaCreacion = fila?.FechaCreacion,
                FechaModificacion = fila?.FechaModificacion
            };
        }).ToList();

        return Ok(ApiResponse<List<ConfiguracionAdminModel>>.Ok(resultado));
    }

    /// <summary>
    /// Actualiza una clave de la lista de ajustes editables. Valida el formato según su propósito.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/configuraciones/{clave}")]
    [ProducesResponseType<ApiResponse<ConfiguracionAdminModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarConfiguracion(string clave, ActualizarConfiguracionModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        clave = clave.Trim().ToLowerInvariant();
        if (!ClavesEditables.TryGetValue(clave, out var descripcion))
            return NotFound(ApiResponse.Error("La clave no está entre los ajustes editables", "CLAVE_NO_ADMITIDA"));

        var (valor, error) = Validar(clave, modelo.Valor);
        if (error is not null)
            return UnprocessableEntity(ApiResponse.Error(error, "VALOR_INVALIDO"));

        var fila = await _db.Configuraciones.FirstOrDefaultAsync(x => x.Clave == clave, ct);
        if (fila is null)
        {
            fila = new Configuracione { Clave = clave, Valor = valor! };
            _db.Configuraciones.Add(fila);
        }
        else
        {
            fila.Valor = valor!;
            fila.Eliminado = false;
        }

        await _db.SaveChangesAsync(ct);

        var guardada = await _db.Configuraciones.AsNoTracking().FirstAsync(x => x.Id == fila.Id, ct);
        return Ok(ApiResponse<ConfiguracionAdminModel>.Ok(new ConfiguracionAdminModel
        {
            Clave = guardada.Clave,
            Valor = guardada.Valor,
            Descripcion = descripcion,
            FechaCreacion = guardada.FechaCreacion,
            FechaModificacion = guardada.FechaModificacion
        }));
    }

    private static (string? Valor, string? Error) Validar(string clave, string? valorRecibido)
    {
        var valor = valorRecibido?.Trim() ?? string.Empty;

        switch (clave)
        {
            case ClavesConfiguracion.PlazoAprobacionMinutos:
                return int.TryParse(valor, out var minutos) && minutos is >= 5 and <= 10080
                    ? (minutos.ToString(), null)
                    : (null, "El plazo debe ser un número entero de minutos entre 5 y 10080");

            case ClavesConfiguracion.CorreoContacto:
                return valor.Length <= 254 && new EmailAddressAttribute().IsValid(valor) && valor.Length > 0
                    ? (valor, null)
                    : (null, "El correo de contacto no es válido");

            case ClavesConfiguracion.TelefonoContacto:
                return valor.Length is >= 7 and <= 30 && valor.All(c => char.IsDigit(c) || c is '+' or '-' or ' ' or '(' or ')')
                    ? (valor, null)
                    : (null, "El teléfono debe tener entre 7 y 30 caracteres: dígitos, espacios, +, -, ( o )");

            default:
                return valor.Length > 0 ? (valor, null) : (null, "El texto no puede quedar vacío");
        }
    }

    private async Task<Dictionary<string, string>> LeerValoresAsync(CancellationToken ct)
    {
        var claves = ClavesEditables.Keys.ToList();
        return await _db.Configuraciones.AsNoTracking()
            .Where(x => claves.Contains(x.Clave) && !x.Eliminado)
            .ToDictionaryAsync(x => x.Clave, x => x.Valor, ct);
    }
}
