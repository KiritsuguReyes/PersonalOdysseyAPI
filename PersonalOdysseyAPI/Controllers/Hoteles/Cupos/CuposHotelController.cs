using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Hoteles.Cupos.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Models;
using PersonalOdysseyAPI.Reglas;
using PersonalOdysseyAPI.Security.Policies;

namespace PersonalOdysseyAPI.Controllers.Hoteles.Cupos;

[ApiController]
public class CuposHotelController : ControllerBase
{
    private const int MaximoNoches = 370;

    private readonly PersonalOdysseyEntities _db;

    public CuposHotelController(PersonalOdysseyEntities db) => _db = db;

    /// <summary>
    /// Muestra cupo asignado, ocupado y restante por noche.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpGet("api/admin/hoteles/{hotelId:int}/disponibilidad")]
    [ProducesResponseType<ApiResponse<CuposHotelModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarCupoHotel(int hotelId, [FromQuery] ConsultarCupoHotelModel filtro, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var desde = HoraHonduras.Normalizar(filtro.Desde!.Value).Date;
        var hasta = HoraHonduras.Normalizar(filtro.Hasta!.Value).Date;

        if (hasta < desde)
            return UnprocessableEntity(ApiResponse.Error("Hasta no puede ser anterior a Desde", "RANGO_INVALIDO"));

        if ((hasta - desde).Days + 1 > MaximoNoches)
            return UnprocessableEntity(ApiResponse.Error($"El rango admite como máximo {MaximoNoches} noches", "RANGO_INVALIDO"));

        var hotelNombre = await _db.Hoteles.AsNoTracking()
            .Where(x => x.Id == hotelId && !x.Eliminado)
            .Select(x => x.Nombre)
            .FirstOrDefaultAsync(ct);
        if (hotelNombre is null)
            return NotFound(ApiResponse.Error("Hotel no encontrado", "HOTEL_NO_ENCONTRADO"));

        var limite = hasta.AddDays(1);
        var filas = await _db.DisponibilidadHotels.AsNoTracking()
            .Where(x => x.HotelId == hotelId && x.Noche >= desde && x.Noche < limite && !x.Eliminado)
            .ToListAsync(ct);
        var porNoche = filas.ToDictionary(x => x.Noche.Date);

        var resultado = new CuposHotelModel { HotelId = hotelId, HotelNombre = hotelNombre };
        for (var noche = desde; noche <= hasta; noche = noche.AddDays(1))
        {
            resultado.Noches.Add(porNoche.TryGetValue(noche, out var fila)
                ? Mapear(fila)
                : new CupoNocheModel { Noche = noche, Registrada = false });
        }

        return Ok(ApiResponse<CuposHotelModel>.Ok(resultado));
    }

    /// <summary>
    /// Crea o actualiza cupo y cierre por noche. Protege el inventario ya apartado.
    /// </summary>
    [Authorize(Policy = AuthPolicies.Admin)]
    [HttpPut("api/admin/hoteles/{hotelId:int}/disponibilidad")]
    [ProducesResponseType<ApiResponse<CuposHotelModel>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GuardarCupoHotel(int hotelId, GuardarCupoHotelModel modelo, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.ValidationError(ModelState));

        var pedidas = modelo.Noches
            .Select(x => new { Noche = HoraHonduras.Normalizar(x.Fecha!.Value).Date, x.CupoAsignado, x.Cerrado })
            .ToList();

        if (pedidas.GroupBy(x => x.Noche).Any(g => g.Count() > 1))
            return UnprocessableEntity(ApiResponse.Error("Cada noche puede aparecer una sola vez", "NOCHE_DUPLICADA"));

        var hotelNombre = await _db.Hoteles.AsNoTracking()
            .Where(x => x.Id == hotelId && !x.Eliminado)
            .Select(x => x.Nombre)
            .FirstOrDefaultAsync(ct);
        if (hotelNombre is null)
            return NotFound(ApiResponse.Error("Hotel no encontrado", "HOTEL_NO_ENCONTRADO"));

        var desde = pedidas.Min(x => x.Noche);
        var limite = pedidas.Max(x => x.Noche).AddDays(1);

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            // Mismo orden de bloqueo que las reservas: hotel_id, noche
            var existentes = await _db.DisponibilidadHotels.FromSql(
                $"""
                SELECT * FROM personal_odyssey_catalogo.disponibilidad_hotel
                WHERE hotel_id = {hotelId} AND noche >= {HoraHonduras.ParametroSql("desde", desde)} AND noche < {HoraHonduras.ParametroSql("limite", limite)}
                ORDER BY noche FOR UPDATE
                """).ToListAsync(ct);
            var porNoche = existentes.ToDictionary(x => x.Noche.Date);

            var resultado = new List<DisponibilidadHotel>();
            foreach (var pedida in pedidas.OrderBy(x => x.Noche))
            {
                if (porNoche.TryGetValue(pedida.Noche, out var fila))
                {
                    var ocupadas = fila.Eliminado ? 0 : fila.HabitacionesOcupadas;
                    if (pedida.CupoAsignado < ocupadas)
                    {
                        await transaction.RollbackAsync(ct);
                        return Conflict(ApiResponse.Error(
                            $"La noche del {pedida.Noche:yyyy-MM-dd} tiene {ocupadas} habitaciones ocupadas; el cupo no puede ser menor",
                            "CUPO_MENOR_A_OCUPADO"));
                    }

                    // Una fila eliminada se reutiliza porque la combinación hotel y noche es única
                    if (fila.Eliminado)
                    {
                        fila.Eliminado = false;
                        fila.HabitacionesOcupadas = 0;
                    }

                    fila.CupoAgencia = pedida.CupoAsignado;
                    fila.Cerrado = pedida.Cerrado;
                    resultado.Add(fila);
                }
                else
                {
                    var nueva = new DisponibilidadHotel
                    {
                        HotelId = hotelId,
                        Noche = pedida.Noche,
                        CupoAgencia = pedida.CupoAsignado,
                        HabitacionesOcupadas = 0,
                        Cerrado = pedida.Cerrado
                    };
                    _db.DisponibilidadHotels.Add(nueva);
                    resultado.Add(nueva);
                }
            }

            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Ok(ApiResponse<CuposHotelModel>.Ok(new CuposHotelModel
            {
                HotelId = hotelId,
                HotelNombre = hotelNombre,
                Noches = resultado.Select(Mapear).ToList()
            }));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private static CupoNocheModel Mapear(DisponibilidadHotel x) => new()
    {
        Noche = x.Noche.Date,
        Registrada = true,
        CupoAsignado = x.CupoAgencia,
        Ocupado = x.HabitacionesOcupadas,
        Restante = Math.Max(0, x.CupoAgencia - x.HabitacionesOcupadas),
        Cerrado = x.Cerrado
    };
}
