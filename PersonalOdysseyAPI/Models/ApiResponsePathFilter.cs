using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PersonalOdysseyAPI.Models;

/// <summary>
/// Completa ApiResponse.Path con la ruta de la petición en todas las respuestas de los controladores.
/// </summary>
public class ApiResponsePathFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult { Value: ApiResponse respuesta })
            respuesta.Path ??= context.HttpContext.Request.Path;
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }
}
