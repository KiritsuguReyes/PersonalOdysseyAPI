using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.GestionReservas.Models;
using PersonalOdysseyAPI.Controllers.Reservas;
using PersonalOdysseyAPI.Controllers.Reservas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Helpers;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.GestionReservas.Contingencias;

/// <summary>
/// Incidentes y alternativas de una reserva concreta. El cliente responde la alternativa desde su panel.
/// </summary>
[ApiController]
public class ContingenciasReservaController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public ContingenciasReservaController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Registra una falla de hotel, transporte u otro servicio. Si trae descripción pública, avisa al cliente.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPost("api/gestion/reservas/{reservaId:int}/incidentes")]
    [ProducesResponseType<ApiResponse<EventoCreadoModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> RegistrarIncidente(int reservaId, RegistrarIncidenteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var reserva = await _db.Reservas.FirstOrDefaultAsync(x => x.Id == reservaId && !x.Eliminado, ct);
        if (reserva is null)
            return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

        var descripcion = ReservaReglas.Limpiar(modelo.DescripcionPublica);
        var evento = await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.Incidente, OrigenesEventoCodigo.Empleado,
            User.UsuarioId(), modelo.Motivo.Trim(), ReservaReglas.Limpiar(modelo.AccionTomada),
            new { modelo.ServicioAfectado, Interno = descripcion is null, MensajeCliente = descripcion }, ct);

        if (descripcion is not null)
            ReservaReglas.AgregarAviso(_db, reserva, $"Reserva #{reserva.Id}: {descripcion}");

        await _db.SaveChangesAsync(ct);

        return StatusCode(StatusCodes.Status201Created, ApiResponse<EventoCreadoModel>.Ok(new EventoCreadoModel
        {
            EventoId = evento.Id,
            ReservaId = reserva.Id,
            Tipo = TiposEventoCodigo.Incidente,
            AvisoGenerado = descripcion is not null
        }, "Incidente registrado"));
    }

    /// <summary>
    /// Publica una alternativa verificable con su impacto en horario y precio. Se registra como evento y avisa al cliente.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Personal)]
    [HttpPost("api/gestion/reservas/{reservaId:int}/alternativas")]
    [ProducesResponseType<ApiResponse<EventoCreadoModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> ProponerAlternativa(int reservaId, ProponerAlternativaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var ahora = HoraHonduras.Ahora();
        var venceEn = HoraHonduras.Normalizar(modelo.VenceEn!.Value);
        if (venceEn <= ahora)
            return UnprocessableEntity(ApiResponse.Error("El vencimiento de la propuesta debe ser futuro", "VENCIMIENTO_INVALIDO"));

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(_db, reservaId, ct);
            if (reserva is null)
                return NotFound(ApiResponse.Error("Reserva no encontrada", "RESERVA_NO_ENCONTRADA"));

            var estado = await ReservaReglas.CodigoEstadoAsync(_db, reserva, ct);
            if (!EstadosReservaCodigo.ConCupoApartado.Contains(estado))
                return Conflict(ApiResponse.Error($"Una reserva {estado} no admite alternativas", "ESTADO_RESERVA_INVALIDO"));

            if (modelo.Seleccion.Viajeros != reserva.Viajeros)
                return UnprocessableEntity(ApiResponse.Error("La alternativa debe mantener la cantidad de viajeros", "SELECCION_NO_VIABLE"));

            var resultado = await Cotizador.CotizarAsync(_db, modelo.Seleccion, reserva, verificarCupo: true, ct);
            if (!resultado.Exito)
                return UnprocessableEntity(ApiResponse.Error($"La alternativa no es viable: {resultado.Mensaje}", "SELECCION_NO_VIABLE"));

            var cotizacion = resultado.Cotizacion!;
            var importeAnterior = (await ReservaConsultas.ImportesAsync(_db, reserva.Id, ct)).TotalAPagar;
            var diferencia = cotizacion.TotalAPagar - importeAnterior;

            await ReemplazarPropuestasPendientesAsync(reserva.Id, ct);

            var mensaje = ReservaReglas.Limpiar(modelo.MensajeCliente)
                          ?? $"Te propusimos un cambio en tu reserva #{reserva.Id}. Respondé antes del {venceEn:dd/MM/yyyy HH:mm}.";

            var propuesta = new DetallePropuesta
            {
                Propuesta = true,
                MensajeCliente = mensaje,
                EstadoPropuesta = DetallePropuesta.Pendiente,
                VenceEn = venceEn,
                Seleccion = Cotizador.Normalizar(cotizacion),
                Cotizacion = cotizacion,
                ImporteAnterior = importeAnterior,
                ImporteNuevo = cotizacion.TotalAPagar,
                Diferencia = diferencia
            };

            var evento = await ReservaReglas.AgregarEventoAsync(_db, reserva, TiposEventoCodigo.CambioItinerario, OrigenesEventoCodigo.Empleado,
                User.UsuarioId(), modelo.Motivo.Trim(), "Alternativa propuesta al cliente", null, ct);
            evento.Detalle = propuesta.Serializar();

            ReservaReglas.AgregarAviso(_db, reserva, mensaje);

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return StatusCode(StatusCodes.Status201Created, ApiResponse<EventoCreadoModel>.Ok(new EventoCreadoModel
            {
                EventoId = evento.Id,
                ReservaId = reserva.Id,
                Tipo = TiposEventoCodigo.CambioItinerario,
                AvisoGenerado = true,
                Propuesta = new PropuestaPublicaModel
                {
                    Estado = propuesta.EstadoPropuesta,
                    VenceEn = venceEn,
                    Itinerario = cotizacion,
                    ImporteAnterior = importeAnterior,
                    ImporteNuevo = cotizacion.TotalAPagar,
                    Diferencia = diferencia
                }
            }, "Alternativa propuesta"));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Una propuesta nueva deja sin efecto las anteriores que el cliente no respondió.
    /// </summary>
    private async Task ReemplazarPropuestasPendientesAsync(int reservaId, CancellationToken ct)
    {
        var tipoId = await _db.IdCatalogoAsync<TiposEventoReserva>(TiposEventoCodigo.CambioItinerario, ct);
        var eventos = await _db.EventosReservas
            .Where(x => x.ReservaId == reservaId && x.TipoEventoReservaId == tipoId && !x.Eliminado)
            .ToListAsync(ct);

        foreach (var evento in eventos)
        {
            var propuesta = DetallePropuesta.Leer(evento.Detalle);
            if (propuesta is null || propuesta.EstadoPropuesta != DetallePropuesta.Pendiente)
                continue;

            propuesta.EstadoPropuesta = "reemplazada";
            evento.Detalle = propuesta.Serializar();
        }
    }
}
