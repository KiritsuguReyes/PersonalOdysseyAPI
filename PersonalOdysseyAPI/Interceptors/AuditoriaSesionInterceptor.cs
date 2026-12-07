using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PersonalOdysseyAPI.Security.Models;

namespace PersonalOdysseyAPI.Interceptors;

/// <summary>
/// Al abrir la conexión de una petición de escritura con el claim UsuarioId, guarda el actor en la sesión
/// de PostgreSQL para que el trigger registrar_auditoria lo registre. Las lecturas no ejecutan la consulta extra.
/// Sin claim (o desde el job), el trigger registra al sistema. Npgsql restablece la sesión al volver al pool.
/// </summary>
public class AuditoriaSesionInterceptor : DbConnectionInterceptor
{
    private static readonly HashSet<string> MetodosEscritura = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete
    };

    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditoriaSesionInterceptor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        var usuarioId = ObtenerActor();
        if (usuarioId is null)
            return;

        using var command = CrearComando(connection, usuarioId);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        var usuarioId = ObtenerActor();
        if (usuarioId is null)
            return;

        await using var command = CrearComando(connection, usuarioId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private string? ObtenerActor()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is null || !MetodosEscritura.Contains(context.Request.Method))
            return null;

        var usuarioId = context.User.FindFirst(AuthClaimTypes.UsuarioId)?.Value;
        return int.TryParse(usuarioId, out _) ? usuarioId : null;
    }

    private static DbCommand CrearComando(DbConnection connection, string usuarioId)
    {
        var command = connection.CreateCommand();
        command.CommandText = "SELECT set_config('personal_odyssey.usuario_id', @id, false)";

        var parametro = command.CreateParameter();
        parametro.ParameterName = "id";
        parametro.Value = usuarioId;
        command.Parameters.Add(parametro);

        return command;
    }
}
