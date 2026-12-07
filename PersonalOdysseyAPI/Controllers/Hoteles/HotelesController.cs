using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Hoteles.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Hoteles;

[ApiController]
public class HotelesController : ControllerBase
{
    private readonly PersonalOdysseyEntities _db;

    public HotelesController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Obtiene los hoteles del catálogo para edición o para asociarlos a paquetes.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/hoteles")]
    [ProducesResponseType<ApiResponse<PaginaModel<HotelResumenModel>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarHoteles([FromQuery] ListarHotelesModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var query = _db.Hoteles.AsNoTracking().Where(x => !x.Eliminado);

        if (filtro.DestinoId is not null)
            query = query.Where(x => x.DestinoId == filtro.DestinoId);

        if (filtro.Activo is not null)
            query = query.Where(x => x.Activo == filtro.Activo);

        var q = ReservaReglas.Limpiar(filtro.Q);
        if (q is not null)
            query = query.Where(x => EF.Functions.ILike(x.Nombre, $"%{q}%"));

        var pagina = await query
            .OrderBy(x => x.Destino.Nombre).ThenBy(x => x.Nombre)
            .Select(x => new HotelResumenModel
            {
                HotelId = x.Id,
                DestinoId = x.DestinoId,
                DestinoNombre = x.Destino.Nombre,
                Departamento = x.Destino.Departamento,
                Nombre = x.Nombre,
                Activo = x.Activo,
                PlanesActivos = x.PlanesHotels.Count(p => p.Activo && !p.Eliminado)
            })
            .PaginarAsync(filtro, ct);

        return Ok(ApiResponse<PaginaModel<HotelResumenModel>>.Ok(pagina));
    }

    /// <summary>
    /// Registra un hotel vinculado a un destino existente.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPost("api/admin/hoteles")]
    [ProducesResponseType<ApiResponse<HotelModel>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> CrearHotel(CrearHotelModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var destinoExiste = await _db.Destinos.AnyAsync(x => x.Id == modelo.DestinoId && !x.Eliminado, ct);
        if (!destinoExiste)
            return UnprocessableEntity(ApiResponse.Error("El destino no existe", "DESTINO_NO_ENCONTRADO"));

        var nombre = modelo.Nombre.Trim();
        if (await ExisteDuplicadoAsync(modelo.DestinoId, nombre, null, ct))
            return Conflict(ApiResponse.Error("Ya existe un hotel con ese nombre en el destino", "HOTEL_DUPLICADO"));

        var hotel = new Hotele
        {
            DestinoId = modelo.DestinoId,
            Nombre = nombre,
            Direccion = ReservaReglas.Limpiar(modelo.Direccion),
            Contacto = ReservaReglas.Limpiar(modelo.Contacto),
            Activo = true
        };

        _db.Hoteles.Add(hotel);
        await _db.SaveChangesAsync(ct);

        var detalle = await ConsultarAsync(hotel.Id, ct);
        return Created($"/api/admin/hoteles/{hotel.Id}", ApiResponse<HotelModel>.Ok(detalle!));
    }

    /// <summary>
    /// Devuelve la ficha del hotel que se editará, con sus datos administrativos.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/hoteles/{hotelId:int}")]
    [ProducesResponseType<ApiResponse<HotelModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerHotel(int hotelId, CancellationToken ct)
    {
        var hotel = await ConsultarAsync(hotelId, ct);
        if (hotel is null)
            return NotFound(ApiResponse.Error("Hotel no encontrado", "HOTEL_NO_ENCONTRADO"));

        return Ok(ApiResponse<HotelModel>.Ok(hotel));
    }

    /// <summary>
    /// Actualiza contacto o estado operativo. Una desactivación retira el hotel de nuevas búsquedas.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPatch("api/admin/hoteles/{hotelId:int}")]
    [ProducesResponseType<ApiResponse<HotelModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ActualizarHotel(int hotelId, ActualizarHotelModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var hotel = await _db.Hoteles.FirstOrDefaultAsync(x => x.Id == hotelId && !x.Eliminado, ct);
        if (hotel is null)
            return NotFound(ApiResponse.Error("Hotel no encontrado", "HOTEL_NO_ENCONTRADO"));

        var nombre = ReservaReglas.Limpiar(modelo.Nombre);
        if (nombre is not null && nombre != hotel.Nombre && await ExisteDuplicadoAsync(hotel.DestinoId, nombre, hotel.Id, ct))
            return Conflict(ApiResponse.Error("Ya existe un hotel con ese nombre en el destino", "HOTEL_DUPLICADO"));

        if (modelo.Activo == false && hotel.Activo)
        {
            var hoy = HoraHonduras.Hoy();
            var conSalidas = await _db.SalidasPaquetes.AnyAsync(x => x.PlanHotel.HotelId == hotel.Id
                                                                     && x.Publicada && !x.Eliminado && x.Entrada >= hoy, ct);
            if (conSalidas)
                return Conflict(ApiResponse.Error(
                    "El hotel tiene salidas de paquete publicadas próximas; ocultalas antes de desactivarlo", "HOTEL_EN_USO"));
        }

        if (nombre is not null)
            hotel.Nombre = nombre;
        if (modelo.Direccion is not null)
            hotel.Direccion = ReservaReglas.Limpiar(modelo.Direccion);
        if (modelo.Contacto is not null)
            hotel.Contacto = ReservaReglas.Limpiar(modelo.Contacto);
        if (modelo.Activo is not null)
            hotel.Activo = modelo.Activo.Value;

        await _db.SaveChangesAsync(ct);

        var detalle = await ConsultarAsync(hotel.Id, ct);
        return Ok(ApiResponse<HotelModel>.Ok(detalle!));
    }

    private Task<bool> ExisteDuplicadoAsync(int destinoId, string nombre, int? excluirId, CancellationToken ct) =>
        _db.Hoteles.AnyAsync(x => x.DestinoId == destinoId && x.Id != excluirId && x.Nombre.ToLower() == nombre.ToLower(), ct);

    private Task<HotelModel?> ConsultarAsync(int hotelId, CancellationToken ct) =>
        _db.Hoteles.AsNoTracking()
            .Where(x => x.Id == hotelId && !x.Eliminado)
            .Select(x => new HotelModel
            {
                HotelId = x.Id,
                DestinoId = x.DestinoId,
                DestinoNombre = x.Destino.Nombre,
                Departamento = x.Destino.Departamento,
                Nombre = x.Nombre,
                Direccion = x.Direccion,
                Contacto = x.Contacto,
                Activo = x.Activo,
                FechaCreacion = x.FechaCreacion,
                FechaModificacion = x.FechaModificacion
            })
            .FirstOrDefaultAsync(ct);
}
