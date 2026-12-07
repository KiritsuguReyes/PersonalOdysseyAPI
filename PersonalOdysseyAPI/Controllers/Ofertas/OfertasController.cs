using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Ofertas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Ofertas;

[ApiController]
public class OfertasController : ControllerBase
{
    private const decimal DescuentoMaximo = 1_000_000m;
    private const int MinimoViajerosMaximo = 50;

    private readonly PersonalOdysseyEntities _db;

    public OfertasController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista promociones vigentes, futuras y desactivadas para administrarlas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/ofertas")]
    [ProducesResponseType<ApiResponse<PaginaModel<OfertaModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarOfertasAdmin([FromQuery] ListarOfertasAdminModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Ofertas.AsNoTracking().Where(x => !x.Eliminado);

        // Filtrar por paquete incluye también las ofertas de sus salidas
        if (filtro.PaqueteId is not null)
            query = query.Where(x => x.PaqueteId == filtro.PaqueteId
                                     || (x.SalidaPaquete != null && x.SalidaPaquete.PaqueteId == filtro.PaqueteId));
        if (filtro.SalidaPaqueteId is not null)
            query = query.Where(x => x.SalidaPaqueteId == filtro.SalidaPaqueteId);
        if (filtro.Activa is not null)
            query = query.Where(x => x.Activa == filtro.Activa);

        if (filtro.Desde is not null)
        {
            var desde = HoraHonduras.Normalizar(filtro.Desde.Value);
            query = query.Where(x => x.VigenteHasta >= desde);
        }

        if (filtro.Hasta is not null)
        {
            var hasta = HoraHonduras.Normalizar(filtro.Hasta.Value);
            query = query.Where(x => x.VigenteDesde <= hasta);
        }

        var ahora = HoraHonduras.Ahora();
        var pagina = await Proyectar(query.OrderByDescending(x => x.VigenteDesde).ThenByDescending(x => x.Id), ahora)
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<OfertaModel>>.Ok(pagina));
    }

    /// <summary>
    /// Registra un descuento por viajero y su mínimo de grupo para un paquete o una salida específica.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/ofertas")]
    [ProducesResponseType<ApiResponse<OfertaModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearOferta(CrearOfertaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if ((modelo.PaqueteId is null) == (modelo.SalidaPaqueteId is null))
            return UnprocessableEntity(ApiResponse.Error(
                "Indicá un paquete o una salida específica, no ambos", "APLICACION_INVALIDA"));

        if (modelo.PaqueteId is not null
            && !await _db.Paquetes.AnyAsync(x => x.Id == modelo.PaqueteId && !x.Eliminado, ct))
            return UnprocessableEntity(ApiResponse.Error("El paquete no existe", "PAQUETE_NO_ENCONTRADO"));

        if (modelo.SalidaPaqueteId is not null
            && !await _db.SalidasPaquetes.AnyAsync(x => x.Id == modelo.SalidaPaqueteId && !x.Eliminado, ct))
            return UnprocessableEntity(ApiResponse.Error("La salida del paquete no existe", "SALIDA_NO_ENCONTRADA"));

        var desde = HoraHonduras.Normalizar(modelo.VigenteDesde!.Value);
        var hasta = HoraHonduras.Normalizar(modelo.VigenteHasta!.Value);

        var error = ValidarRegla(modelo.DescuentoPersona, modelo.MinimoViajeros, desde, hasta);
        if (error is not null)
            return error;

        var oferta = new Oferta
        {
            Nombre = modelo.Nombre.Trim(),
            PaqueteId = modelo.PaqueteId,
            SalidaPaqueteId = modelo.SalidaPaqueteId,
            DescuentoPersona = modelo.DescuentoPersona,
            MinimoViajeros = modelo.MinimoViajeros,
            VigenteDesde = desde,
            VigenteHasta = hasta,
            Activa = true
        };

        _db.Ofertas.Add(oferta);
        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.Ofertas.AsNoTracking().Where(x => x.Id == oferta.Id), HoraHonduras.Ahora()).FirstAsync(ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<OfertaModel>.Ok(detalle));
    }

    /// <summary>
    /// Ajusta vigencia, importe o activación para las siguientes cotizaciones.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/ofertas/{ofertaId:int}")]
    [ProducesResponseType<ApiResponse<OfertaModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarOferta(int ofertaId, ActualizarOfertaModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var oferta = await _db.Ofertas.FirstOrDefaultAsync(x => x.Id == ofertaId && !x.Eliminado, ct);
        if (oferta is null)
            return NotFound(ApiResponse.Error("Oferta no encontrada", "OFERTA_NO_ENCONTRADA"));

        var descuento = modelo.DescuentoPersona ?? oferta.DescuentoPersona;
        var minimo = modelo.MinimoViajeros ?? oferta.MinimoViajeros;
        var desde = modelo.VigenteDesde is null ? oferta.VigenteDesde : HoraHonduras.Normalizar(modelo.VigenteDesde.Value);
        var hasta = modelo.VigenteHasta is null ? oferta.VigenteHasta : HoraHonduras.Normalizar(modelo.VigenteHasta.Value);

        var error = ValidarRegla(descuento, minimo, desde, hasta);
        if (error is not null)
            return error;

        if (modelo.Nombre is not null)
            oferta.Nombre = modelo.Nombre.Trim();
        if (modelo.Activa is not null)
            oferta.Activa = modelo.Activa.Value;

        oferta.DescuentoPersona = descuento;
        oferta.MinimoViajeros = minimo;
        oferta.VigenteDesde = desde;
        oferta.VigenteHasta = hasta;

        await _db.SaveChangesAsync(ct);

        var detalle = await Proyectar(_db.Ofertas.AsNoTracking().Where(x => x.Id == oferta.Id), HoraHonduras.Ahora()).FirstAsync(ct);
        return Ok(ApiResponse<OfertaModel>.Ok(detalle));
    }

    private IActionResult? ValidarRegla(decimal descuento, int minimo, DateTime desde, DateTime hasta)
    {
        if (descuento <= 0 || descuento > DescuentoMaximo || decimal.Round(descuento, 2) != descuento)
            return UnprocessableEntity(ApiResponse.Error(
                "El descuento por persona debe ser mayor que cero y tener como máximo dos decimales", "DESCUENTO_INVALIDO"));

        if (minimo < 1 || minimo > MinimoViajerosMaximo)
            return UnprocessableEntity(ApiResponse.Error(
                $"El mínimo de viajeros debe estar entre 1 y {MinimoViajerosMaximo}", "MINIMO_VIAJEROS_INVALIDO"));

        if (hasta <= desde)
            return UnprocessableEntity(ApiResponse.Error("El fin de la vigencia debe ser posterior al inicio", "VIGENCIA_INVALIDA"));

        return null;
    }

    private static IQueryable<OfertaModel> Proyectar(IQueryable<Oferta> query, DateTime ahora) =>
        query.Select(x => new OfertaModel
        {
            OfertaId = x.Id,
            Nombre = x.Nombre,
            PaqueteId = x.PaqueteId,
            SalidaPaqueteId = x.SalidaPaqueteId,
            PaqueteNombre = x.Paquete != null
                ? x.Paquete.Nombre
                : x.SalidaPaquete != null ? x.SalidaPaquete.Paquete.Nombre : string.Empty,
            SalidaEntrada = x.SalidaPaquete != null ? x.SalidaPaquete.Entrada : null,
            DescuentoPersona = x.DescuentoPersona,
            MinimoViajeros = x.MinimoViajeros,
            VigenteDesde = x.VigenteDesde,
            VigenteHasta = x.VigenteHasta,
            Activa = x.Activa,
            Situacion = !x.Activa ? "desactivada"
                : x.VigenteDesde > ahora ? "futura"
                : x.VigenteHasta < ahora ? "vencida"
                : "vigente"
        });
}
