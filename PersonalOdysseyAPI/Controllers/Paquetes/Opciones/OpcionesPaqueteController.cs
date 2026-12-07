using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Paquetes.Opciones.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Paquetes.Opciones;

[ApiController]
public class OpcionesPaqueteController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public OpcionesPaqueteController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista alternativas y ajustes de precio de una fecha, incluyendo opciones inactivas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/salidas-paquete/{salidaId:int}/opciones")]
    [ProducesResponseType<ApiResponse<List<OpcionPaqueteModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarOpcionesPaquete(int salidaId, CancellationToken ct)
    {
        var existe = await _db.SalidasPaquetes.AnyAsync(x => x.Id == salidaId && !x.Eliminado, ct);
        if (!existe)
            return NotFound(ApiResponse.Error("Salida no encontrada", "SALIDA_NO_ENCONTRADA"));

        var opciones = await Proyectar(_db.OpcionesPaquetes.AsNoTracking()
                .Where(x => x.SalidaPaqueteId == salidaId && !x.Eliminado)
                .OrderBy(x => x.TipoOpcionPaqueteId).ThenBy(x => x.Id))
            .ToListAsync(ct);

        return Ok(ApiResponse<List<OpcionPaqueteModel>>.Ok(opciones));
    }

    /// <summary>
    /// Registra un cambio de plan, ida, vuelta o noches en una salida personalizable.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/salidas-paquete/{salidaId:int}/opciones")]
    [ProducesResponseType<ApiResponse<OpcionPaqueteModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearOpcionPaquete(int salidaId, CrearOpcionPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var salida = await _db.SalidasPaquetes.AsNoTracking()
            .Include(x => x.Paquete)
            .Include(x => x.PlanHotel).ThenInclude(x => x.Hotel)
            .Include(x => x.TransporteIda).ThenInclude(x => x.Servicio)
            .Include(x => x.TransporteVuelta).ThenInclude(x => x.Servicio)
            .FirstOrDefaultAsync(x => x.Id == salidaId && !x.Eliminado && !x.Paquete.Eliminado, ct);
        if (salida is null)
            return NotFound(ApiResponse.Error("Salida no encontrada", "SALIDA_NO_ENCONTRADA"));

        if (!salida.Paquete.Personalizable)
            return UnprocessableEntity(ApiResponse.Error("El paquete no permite cambios", "PAQUETE_NO_PERSONALIZABLE"));

        var tipo = await _db.TiposOpcionPaquetes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == modelo.TipoId && !x.Eliminado, ct);
        if (tipo is null)
            return UnprocessableEntity(ApiResponse.Error("El tipo de opción no existe", "TIPO_OPCION_INVALIDO"));

        var error = await ValidarSegunTipoAsync(tipo.Codigo, salida, modelo, ct);
        if (error is not null)
            return UnprocessableEntity(ApiResponse.Error(error, "OPCION_INCOMPATIBLE"));

        var opcion = new OpcionesPaquete
        {
            SalidaPaqueteId = salidaId,
            TipoOpcionPaqueteId = tipo.Id,
            PlanHotelId = tipo.Codigo == TiposOpcionCodigo.PlanHotel ? modelo.PlanHotelId : null,
            SalidaTransporteId = tipo.Codigo is TiposOpcionCodigo.Ida or TiposOpcionCodigo.Vuelta ? modelo.SalidaTransporteId : null,
            NochesAdicionales = tipo.Codigo == TiposOpcionCodigo.Noches ? modelo.NochesAdicionales : null,
            AjustePersona = modelo.AjustePersona!.Value,
            Activa = true
        };

        _db.OpcionesPaquetes.Add(opcion);
        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.OpcionesPaquetes.AsNoTracking().Where(x => x.Id == opcion.Id)).FirstAsync(ct);
        return Created($"/api/admin/salidas-paquete/{salidaId}/opciones", ApiResponse<OpcionPaqueteModel>.Ok(detalle));
    }

    /// <summary>
    /// Ajusta el importe o la activación de una alternativa de esa fecha.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/salidas-paquete/{salidaId:int}/opciones/{opcionId:int}")]
    [ProducesResponseType<ApiResponse<OpcionPaqueteModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarOpcionPaquete(int salidaId, int opcionId, ActualizarOpcionPaqueteModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var opcion = await _db.OpcionesPaquetes
            .Include(x => x.SalidaPaquete).ThenInclude(x => x.Paquete)
            .FirstOrDefaultAsync(x => x.Id == opcionId && x.SalidaPaqueteId == salidaId && !x.Eliminado && !x.SalidaPaquete.Eliminado, ct);
        if (opcion is null)
            return NotFound(ApiResponse.Error("La opción no corresponde a esa salida", "OPCION_NO_ENCONTRADA"));

        if (modelo.Activa == true && !opcion.SalidaPaquete.Paquete.Personalizable)
            return UnprocessableEntity(ApiResponse.Error("El paquete no permite cambios", "PAQUETE_NO_PERSONALIZABLE"));

        if (modelo.AjustePersona is not null)
            opcion.AjustePersona = modelo.AjustePersona.Value;

        if (modelo.Activa is not null)
            opcion.Activa = modelo.Activa.Value;

        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.OpcionesPaquetes.AsNoTracking().Where(x => x.Id == opcion.Id)).FirstAsync(ct);
        return Ok(ApiResponse<OpcionPaqueteModel>.Ok(detalle));
    }

    /// <summary>
    /// Verifica que el servicio enviado corresponda al tipo y sea compatible con la salida base.
    /// </summary>
    private async Task<string?> ValidarSegunTipoAsync(string tipoCodigo, SalidasPaquete salida, CrearOpcionPaqueteModel modelo, CancellationToken ct)
    {
        switch (tipoCodigo)
        {
            case TiposOpcionCodigo.PlanHotel:
            {
                if (modelo.PlanHotelId is null || modelo.SalidaTransporteId is not null || modelo.NochesAdicionales is not null)
                    return "Una opción de plan de hotel solo lleva PlanHotelId";

                if (modelo.PlanHotelId == salida.PlanHotelId)
                    return "El plan es el mismo de la salida base";

                var plan = await _db.PlanesHotels.AsNoTracking().Include(x => x.Hotel)
                    .FirstOrDefaultAsync(x => x.Id == modelo.PlanHotelId && !x.Eliminado, ct);
                if (plan is null || !plan.Activo || !plan.Hotel.Activo || plan.Hotel.Eliminado)
                    return "El plan no existe o está inactivo";

                if (plan.Hotel.DestinoId != salida.PlanHotel.Hotel.DestinoId)
                    return "El plan debe estar en el mismo destino de la salida";

                if (plan.VigenteDesde.Date > salida.Entrada.Date
                    || (plan.VigenteHasta is not null && plan.VigenteHasta.Value.Date < salida.Salida.Date.AddDays(-1)))
                    return "El plan no está vigente para todas las noches de la salida";

                var duplicada = await _db.OpcionesPaquetes.AnyAsync(x => x.SalidaPaqueteId == salida.Id
                    && x.PlanHotelId == modelo.PlanHotelId && !x.Eliminado, ct);
                return duplicada ? "Ya existe una opción con ese plan" : null;
            }

            case TiposOpcionCodigo.Ida:
            case TiposOpcionCodigo.Vuelta:
            {
                if (modelo.SalidaTransporteId is null || modelo.PlanHotelId is not null || modelo.NochesAdicionales is not null)
                    return "Una opción de transporte solo lleva SalidaTransporteId";

                var esIda = tipoCodigo == TiposOpcionCodigo.Ida;
                var baseId = esIda ? salida.TransporteIdaId : salida.TransporteVueltaId;
                if (modelo.SalidaTransporteId == baseId)
                    return "El transporte es el mismo de la salida base";

                var tramo = await _db.SalidasTransportes.AsNoTracking().Include(x => x.Servicio)
                    .FirstOrDefaultAsync(x => x.Id == modelo.SalidaTransporteId && !x.Eliminado, ct);
                if (tramo is null || !tramo.Servicio.Activo || tramo.Servicio.Eliminado)
                    return "La salida de transporte no existe o su servicio está inactivo";

                var destinoHotel = salida.PlanHotel.Hotel.DestinoId;
                if (esIda)
                {
                    var compatible = tramo.Servicio.DestinoId == destinoHotel
                                     && tramo.Servicio.OrigenId == salida.TransporteIda.Servicio.OrigenId
                                     && (tramo.SaleEn.Date == salida.Entrada.Date || tramo.LlegaEn.Date == salida.Entrada.Date);
                    if (!compatible)
                        return "La ida alternativa debe salir del mismo origen y llegar al destino el día de entrada";
                }
                else
                {
                    // Una vuelta alternativa puede salir otro día si se combina con una opción de noches
                    var compatible = tramo.Servicio.OrigenId == destinoHotel
                                     && tramo.Servicio.DestinoId == salida.TransporteVuelta.Servicio.DestinoId
                                     && tramo.SaleEn.Date >= salida.Salida.Date;
                    if (!compatible)
                        return "La vuelta alternativa debe salir del destino hacia el mismo origen, desde la fecha de salida del hotel";
                }

                var duplicada = await _db.OpcionesPaquetes.AnyAsync(x => x.SalidaPaqueteId == salida.Id
                    && x.TipoOpcionPaqueteId == modelo.TipoId && x.SalidaTransporteId == modelo.SalidaTransporteId && !x.Eliminado, ct);
                return duplicada ? "Ya existe una opción con ese transporte" : null;
            }

            case TiposOpcionCodigo.Noches:
            {
                if (modelo.NochesAdicionales is null or <= 0 || modelo.PlanHotelId is not null || modelo.SalidaTransporteId is not null)
                    return "Una opción de noches solo lleva NochesAdicionales mayor a cero";

                var duplicada = await _db.OpcionesPaquetes.AnyAsync(x => x.SalidaPaqueteId == salida.Id
                    && x.NochesAdicionales == modelo.NochesAdicionales && !x.Eliminado, ct);
                return duplicada ? "Ya existe una opción con esa cantidad de noches" : null;
            }

            default:
                return "Tipo de opción no soportado";
        }
    }

    private static IQueryable<OpcionPaqueteModel> Proyectar(IQueryable<OpcionesPaquete> query) =>
        query.Select(x => new OpcionPaqueteModel
        {
            OpcionId = x.Id,
            SalidaPaqueteId = x.SalidaPaqueteId,
            TipoId = x.TipoOpcionPaqueteId,
            TipoCodigo = x.TipoOpcionPaquete.Codigo,
            TipoNombre = x.TipoOpcionPaquete.Nombre,
            PlanHotelId = x.PlanHotelId,
            PlanNombre = x.PlanHotel != null ? x.PlanHotel.Nombre : null,
            HotelNombre = x.PlanHotel != null ? x.PlanHotel.Hotel.Nombre : null,
            SalidaTransporteId = x.SalidaTransporteId,
            TransporteSaleEn = x.SalidaTransporte != null ? x.SalidaTransporte.SaleEn : null,
            TransporteOperador = x.SalidaTransporte != null ? x.SalidaTransporte.Servicio.Operador : null,
            NochesAdicionales = x.NochesAdicionales,
            AjustePersona = x.AjustePersona,
            Activa = x.Activa
        });
}
