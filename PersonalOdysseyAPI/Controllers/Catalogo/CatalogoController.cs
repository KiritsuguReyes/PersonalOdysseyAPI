using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Catalogo.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Controllers.Catalogo;

/// <summary>
/// Consulta pública de lo publicado. La disponibilidad se calcula con el estado y los cupos registrados.
/// </summary>
[ApiController]
public class CatalogoController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public CatalogoController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Lista destinos activos para filtros y el formulario de viajes personalizados.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogo/destinos")]
    [ProducesResponseType<ApiResponse<PaginaModel<DestinoPublicoModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarDestinos([FromQuery] FiltroDestinosModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Destinos.AsNoTracking().Where(x => x.Activo && !x.Eliminado);

        var q = ReservaReglas.Limpiar(filtro.Q);
        if (q is not null)
            query = query.Where(x => EF.Functions.ILike(x.Nombre, $"%{q}%") || EF.Functions.ILike(x.Departamento, $"%{q}%"));

        var pagina = await query
            .OrderBy(x => x.Nombre)
            .Select(x => new DestinoPublicoModel { Id = x.Id, Nombre = x.Nombre, Departamento = x.Departamento })
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<DestinoPublicoModel>>.Ok(pagina));
    }

    /// <summary>
    /// Lista paquetes publicados con próximas salidas, precio desde y portada.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogo/paquetes")]
    [ProducesResponseType<ApiResponse<PaginaModel<PaqueteResumenModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPaquetes([FromQuery] FiltroPaquetesModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var salidas = SalidasVendibles(HoraHonduras.Normalizar(filtro.Desde), HoraHonduras.Normalizar(filtro.Hasta), filtro.Viajeros);

        var query = _db.Paquetes.AsNoTracking()
            .Where(x => x.Publicado && !x.Eliminado && salidas.Any(s => s.PaqueteId == x.Id));

        if (filtro.DestinoId is not null)
            query = query.Where(x => x.DestinoId == filtro.DestinoId);

        var pagina = await query
            .Select(x => new PaqueteResumenModel
            {
                PaqueteId = x.Id,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                DestinoId = x.DestinoId,
                Destino = x.Destino.Nombre,
                NochesBase = x.NochesBase,
                Personalizable = x.Personalizable,
                ProximaSalida = salidas.Where(s => s.PaqueteId == x.Id).Min(s => (DateTime?)s.Entrada),
                PrecioDesde = salidas.Where(s => s.PaqueteId == x.Id).Min(s => (decimal?)s.PrecioBasePersona),
                Portada = x.ImagenesPaquetes.Where(i => !i.Eliminado).OrderBy(i => i.Orden).Select(i => i.ReferenciaArchivo).FirstOrDefault()
            })
            .OrderBy(x => x.ProximaSalida).ThenBy(x => x.PaqueteId)
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<PaqueteResumenModel>>.Ok(pagina));
    }

    /// <summary>
    /// Ficha pública del paquete: descripción, duración, carrusel ordenado y si permite cambios.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogo/paquetes/{paqueteId:int}")]
    [ProducesResponseType<ApiResponse<PaqueteDetalleModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPaquete(int paqueteId, CancellationToken ct)
    {
        var paquete = await _db.Paquetes.AsNoTracking()
            .Where(x => x.Id == paqueteId && x.Publicado && !x.Eliminado)
            .Select(x => new PaqueteDetalleModel
            {
                PaqueteId = x.Id,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                DestinoId = x.DestinoId,
                Destino = x.Destino.Nombre,
                Departamento = x.Destino.Departamento,
                NochesBase = x.NochesBase,
                Personalizable = x.Personalizable,
                Imagenes = x.ImagenesPaquetes.Where(i => !i.Eliminado).OrderBy(i => i.Orden)
                    .Select(i => new ImagenCarruselModel
                    {
                        ImagenId = i.Id,
                        Referencia = i.ReferenciaArchivo,
                        TextoAlternativo = i.TextoAlternativo,
                        Orden = i.Orden
                    }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (paquete is null)
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        return Ok(ApiResponse<PaqueteDetalleModel>.Ok(paquete));
    }

    /// <summary>
    /// Salidas concretas del paquete con horario de ida, precio base y disponibilidad consultada.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogo/paquetes/{paqueteId:int}/salidas")]
    [ProducesResponseType<ApiResponse<PaginaModel<SalidaPaqueteResumenModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarSalidasPaquete(int paqueteId, [FromQuery] FiltroSalidasPaqueteModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        if (!await _db.Paquetes.AnyAsync(x => x.Id == paqueteId && x.Publicado && !x.Eliminado, ct))
            return NotFound(ApiResponse.Error("Paquete no encontrado", "PAQUETE_NO_ENCONTRADO"));

        var pagina = await SalidasVendibles(HoraHonduras.Normalizar(filtro.Desde), HoraHonduras.Normalizar(filtro.Hasta), null)
            .Where(x => x.PaqueteId == paqueteId)
            .OrderBy(x => x.Entrada).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Entrada,
                x.Salida,
                x.PlanHotel.HotelId,
                SaleIdaEn = x.TransporteIda.SaleEn,
                SaleVueltaEn = x.TransporteVuelta.SaleEn,
                x.PrecioBasePersona,
                AsientosIda = x.TransporteIda.CupoAgencia - x.TransporteIda.AsientosOcupados,
                AsientosVuelta = x.TransporteVuelta.CupoAgencia - x.TransporteVuelta.AsientosOcupados
            })
            .PaginarAsync(filtro, ct);

        var viajeros = filtro.Viajeros ?? 1;
        var habitaciones = filtro.Habitaciones ?? 1;
        var cupoHotel = await CupoMinimoPorSalidaAsync(pagina.Items.Select(x => (x.Id, x.HotelId, x.Entrada, x.Salida)).ToList(), ct);

        var resultado = new PaginaModel<SalidaPaqueteResumenModel>
        {
            Pagina = pagina.Pagina,
            Tamano = pagina.Tamano,
            Total = pagina.Total,
            Items = pagina.Items.Select(x => new SalidaPaqueteResumenModel
            {
                SalidaId = x.Id,
                Entrada = x.Entrada,
                Salida = x.Salida,
                SaleIdaEn = x.SaleIdaEn,
                SaleVueltaEn = x.SaleVueltaEn,
                PrecioBasePersona = x.PrecioBasePersona,
                Disponible = x.AsientosIda >= viajeros && x.AsientosVuelta >= viajeros && cupoHotel[x.Id] >= habitaciones
            }).ToList()
        };

        return Ok(ApiResponse<PaginaModel<SalidaPaqueteResumenModel>>.Ok(resultado));
    }

    /// <summary>
    /// Hotel, plan, ida, vuelta, horarios, precio base y opciones vigentes de una salida publicada.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogo/salidas-paquete/{salidaId:int}")]
    [ProducesResponseType<ApiResponse<SalidaPaqueteDetalleModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerSalidaPaquete(int salidaId, [FromQuery] FiltroSalidaPaqueteModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var salida = await _db.SalidasPaquetes.AsNoTracking()
            .Where(x => x.Id == salidaId && x.Publicada && !x.Eliminado && x.Paquete.Publicado && !x.Paquete.Eliminado)
            .Select(x => new SalidaPaqueteDetalleModel
            {
                SalidaId = x.Id,
                PaqueteId = x.PaqueteId,
                Paquete = x.Paquete.Nombre,
                Personalizable = x.Paquete.Personalizable,
                Entrada = x.Entrada,
                Salida = x.Salida,
                HotelId = x.PlanHotel.HotelId,
                Hotel = x.PlanHotel.Hotel.Nombre,
                DireccionHotel = x.PlanHotel.Hotel.Direccion,
                PlanHotelId = x.PlanHotelId,
                Plan = x.PlanHotel.Nombre,
                Alimentacion = x.PlanHotel.TipoAlimentacion.Nombre,
                Ida = new TramoPublicoModel
                {
                    SalidaId = x.TransporteIdaId,
                    Operador = x.TransporteIda.Servicio.Operador,
                    Medio = x.TransporteIda.Servicio.MedioTransporte.Nombre,
                    Origen = x.TransporteIda.Servicio.Origen.Nombre,
                    Destino = x.TransporteIda.Servicio.Destino.Nombre,
                    SaleEn = x.TransporteIda.SaleEn,
                    LlegaEn = x.TransporteIda.LlegaEn
                },
                Vuelta = new TramoPublicoModel
                {
                    SalidaId = x.TransporteVueltaId,
                    Operador = x.TransporteVuelta.Servicio.Operador,
                    Medio = x.TransporteVuelta.Servicio.MedioTransporte.Nombre,
                    Origen = x.TransporteVuelta.Servicio.Origen.Nombre,
                    Destino = x.TransporteVuelta.Servicio.Destino.Nombre,
                    SaleEn = x.TransporteVuelta.SaleEn,
                    LlegaEn = x.TransporteVuelta.LlegaEn
                },
                PrecioBasePersona = x.PrecioBasePersona,
                Opciones = x.Paquete.Personalizable
                    ? x.OpcionesPaquetes.Where(o => o.Activa && !o.Eliminado)
                        .OrderBy(o => o.TipoOpcionPaqueteId).ThenBy(o => o.AjustePersona)
                        .Select(o => new OpcionPublicaModel
                        {
                            OpcionId = o.Id,
                            Tipo = o.TipoOpcionPaquete.Codigo,
                            TipoNombre = o.TipoOpcionPaquete.Nombre,
                            PlanHotelId = o.PlanHotelId,
                            Plan = o.PlanHotel != null ? o.PlanHotel.Nombre : null,
                            SalidaTransporteId = o.SalidaTransporteId,
                            SaleEn = o.SalidaTransporte != null ? o.SalidaTransporte.SaleEn : null,
                            NochesAdicionales = o.NochesAdicionales,
                            AjustePersona = o.AjustePersona
                        }).ToList()
                    : new List<OpcionPublicaModel>()
            })
            .FirstOrDefaultAsync(ct);

        if (salida is null)
            return NotFound(ApiResponse.Error("Salida no publicada", "SALIDA_NO_ENCONTRADA"));

        salida.Noches = (salida.Salida.Date - salida.Entrada.Date).Days;

        if (filtro.Viajeros is not null)
        {
            var ida = await _db.SalidasTransportes.AsNoTracking().Include(x => x.EstadoSalidaTransporte).FirstAsync(x => x.Id == salida.Ida.SalidaId, ct);
            var vuelta = await _db.SalidasTransportes.AsNoTracking().Include(x => x.EstadoSalidaTransporte).FirstAsync(x => x.Id == salida.Vuelta.SalidaId, ct);
            var programadas = ida.EstadoSalidaTransporte.Codigo == EstadosSalidaCodigo.Programada
                              && vuelta.EstadoSalidaTransporte.Codigo == EstadosSalidaCodigo.Programada;

            salida.Disponible = programadas && await Cotizador.VerificarCupoAsync(_db, salida.HotelId, salida.Entrada.Date, salida.Salida.Date, 1,
                ida, vuelta, filtro.Viajeros.Value, null, ct) is null;
        }

        return Ok(ApiResponse<SalidaPaqueteDetalleModel>.Ok(salida));
    }

    /// <summary>
    /// Promociones vigentes de paquetes publicados. El mínimo de viajeros se vuelve a verificar al cotizar.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("api/catalogo/ofertas")]
    [ProducesResponseType<ApiResponse<List<OfertaPublicaModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarOfertas([FromQuery] FiltroOfertasPublicasModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var ahora = HoraHonduras.Ahora();
        var query = _db.Ofertas.AsNoTracking()
            .Where(x => x.Activa && !x.Eliminado && x.VigenteDesde <= ahora && x.VigenteHasta >= ahora)
            .Where(x => (x.Paquete != null && x.Paquete.Publicado && !x.Paquete.Eliminado)
                        || (x.SalidaPaquete != null && x.SalidaPaquete.Publicada && !x.SalidaPaquete.Eliminado
                            && x.SalidaPaquete.Paquete.Publicado && !x.SalidaPaquete.Paquete.Eliminado));

        if (filtro.PaqueteId is not null)
            query = query.Where(x => x.PaqueteId == filtro.PaqueteId
                                     || (x.SalidaPaquete != null && x.SalidaPaquete.PaqueteId == filtro.PaqueteId));

        if (filtro.SalidaPaqueteId is not null)
            query = query.Where(x => x.SalidaPaqueteId == filtro.SalidaPaqueteId
                                     || (x.SalidaPaqueteId == null && _db.SalidasPaquetes
                                         .Any(s => s.Id == filtro.SalidaPaqueteId && s.PaqueteId == x.PaqueteId)));

        if (filtro.Viajeros is not null)
            query = query.Where(x => x.MinimoViajeros <= filtro.Viajeros);

        var ofertas = await query
            .OrderByDescending(x => x.DescuentoPersona).ThenBy(x => x.VigenteHasta)
            .Select(x => new OfertaPublicaModel
            {
                OfertaId = x.Id,
                Nombre = x.Nombre,
                PaqueteId = x.PaqueteId ?? x.SalidaPaquete!.PaqueteId,
                SalidaPaqueteId = x.SalidaPaqueteId,
                Paquete = x.Paquete != null ? x.Paquete.Nombre : x.SalidaPaquete!.Paquete.Nombre,
                DescuentoPersona = x.DescuentoPersona,
                MinimoViajeros = x.MinimoViajeros,
                VigenteDesde = x.VigenteDesde,
                VigenteHasta = x.VigenteHasta
            })
            .ToListAsync(ct);

        return Ok(ApiResponse<List<OfertaPublicaModel>>.Ok(ofertas));
    }

    /// <summary>
    /// Salidas publicadas y futuras de paquetes publicados con transporte programado.
    /// </summary>
    private IQueryable<SalidasPaquete> SalidasVendibles(DateTime? desde, DateTime? hasta, int? viajeros)
    {
        var ahora = HoraHonduras.Ahora();
        var query = _db.SalidasPaquetes.AsNoTracking()
            .Where(x => x.Publicada && !x.Eliminado && x.Paquete.Publicado && !x.Paquete.Eliminado
                        && x.TransporteIda.SaleEn > ahora
                        && x.TransporteIda.EstadoSalidaTransporte.Codigo == EstadosSalidaCodigo.Programada
                        && x.TransporteVuelta.EstadoSalidaTransporte.Codigo == EstadosSalidaCodigo.Programada
                        && x.PlanHotel.Activo && x.PlanHotel.Hotel.Activo);

        if (desde is not null)
            query = query.Where(x => x.Entrada >= desde.Value.Date);

        if (hasta is not null)
            query = query.Where(x => x.Entrada < hasta.Value.Date.AddDays(1));

        if (viajeros is not null)
            query = query.Where(x => x.TransporteIda.CupoAgencia - x.TransporteIda.AsientosOcupados >= viajeros
                                     && x.TransporteVuelta.CupoAgencia - x.TransporteVuelta.AsientosOcupados >= viajeros);

        return query;
    }

    /// <summary>
    /// Habitaciones libres en la noche más ocupada de cada salida (0 si falta una noche o está cerrada).
    /// </summary>
    private async Task<Dictionary<int, int>> CupoMinimoPorSalidaAsync(List<(int Id, int HotelId, DateTime Entrada, DateTime Salida)> salidas, CancellationToken ct)
    {
        var resultado = new Dictionary<int, int>();
        if (salidas.Count == 0)
            return resultado;

        var hoteles = salidas.Select(x => x.HotelId).Distinct().ToList();
        var desde = salidas.Min(x => x.Entrada.Date);
        var hasta = salidas.Max(x => x.Salida.Date);

        var noches = await _db.DisponibilidadHotels.AsNoTracking()
            .Where(x => hoteles.Contains(x.HotelId) && x.Noche >= desde && x.Noche < hasta && !x.Eliminado)
            .Select(x => new { x.HotelId, x.Noche, Libres = x.Cerrado ? 0 : x.CupoAgencia - x.HabitacionesOcupadas })
            .ToListAsync(ct);

        var porNoche = noches.ToDictionary(x => (x.HotelId, x.Noche.Date), x => x.Libres);

        foreach (var salida in salidas)
        {
            var minimo = int.MaxValue;
            for (var noche = salida.Entrada.Date; noche < salida.Salida.Date; noche = noche.AddDays(1))
                minimo = Math.Min(minimo, porNoche.GetValueOrDefault((salida.HotelId, noche), 0));

            resultado[salida.Id] = minimo == int.MaxValue ? 0 : minimo;
        }

        return resultado;
    }
}
