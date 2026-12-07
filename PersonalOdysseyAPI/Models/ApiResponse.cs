using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Models;

/// <summary>
/// Respuesta común de la API. Path se completa con ApiResponsePathFilter antes de serializar.
/// </summary>
public class ApiResponse
{
    [JsonPropertyOrder(0)]
    public bool Success { get; set; }

    [JsonPropertyOrder(1)]
    public string? Message { get; set; }

    [JsonPropertyOrder(2)]
    public string? ErrorCode { get; set; }

    [JsonPropertyOrder(3)]
    public DateTime Timestamp { get; set; } = HoraHonduras.Ahora();

    [JsonPropertyOrder(4)]
    public string? Path { get; set; }

    [JsonPropertyOrder(6)]
    public Dictionary<string, string[]>? Errors { get; set; }

    public static ApiResponse Ok(string? message = null) => new() { Success = true, Message = message };

    public static ApiResponse Error(string message, string errorCode, Dictionary<string, string[]>? errors = null) =>
        new() { Success = false, Message = message, ErrorCode = errorCode, Errors = errors };

    public static ApiResponse ValidationError(ModelStateDictionary modelState)
    {
        var errors = modelState
            .Where(x => x.Value is { Errors.Count: > 0 })
            .ToDictionary(
                x => x.Key,
                x => x.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Valor inválido" : e.ErrorMessage)
                    .ToArray());

        return Error("La solicitud tiene datos inválidos", CodigosError.ValidacionFallida, errors);
    }
}

public class ApiResponse<T> : ApiResponse
{
    [JsonPropertyOrder(5)]
    public T? Data { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new() { Success = true, Message = message, Data = data };
}

/// <summary>
/// Página de resultados: Pagina, Tamano, Items y Total.
/// </summary>
public class PaginaModel<T>
{
    public int Pagina { get; set; }
    public int Tamano { get; set; }
    public List<T> Items { get; set; } = [];
    public int Total { get; set; }
}

/// <summary>
/// Códigos estables para ApiResponse.ErrorCode que se repiten entre controladores.
/// </summary>
public static class CodigosError
{
    public const string ValidacionFallida = "VALIDACION_FALLIDA";
    public const string NoAutenticado = "NO_AUTENTICADO";
    public const string SinPermiso = "SIN_PERMISO";
    public const string ErrorInterno = "ERROR_INTERNO";
    public const string RegistroDuplicado = "REGISTRO_DUPLICADO";
    public const string ReferenciaInvalida = "REFERENCIA_INVALIDA";
    public const string RutaNoEncontrada = "RUTA_NO_ENCONTRADA";
}
