using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Controllers.Operaciones;

[ApiController]
public class OperacionesController : ControllerBase
{
    /// <summary>
    /// Señal mínima para comprobar que el API responde. No expone datos internos.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("/health")]
    [ProducesResponseType<ApiResponse<EstadoServicioModel>>(StatusCodes.Status200OK)]
    public IActionResult VerificarServicio() =>
        Ok(ApiResponse<EstadoServicioModel>.Ok(new EstadoServicioModel { Estado = "ok", Hora = HoraHonduras.Ahora() }));

    public class EstadoServicioModel
    {
        public string Estado { get; set; } = string.Empty;
        public DateTime Hora { get; set; }
    }
}
