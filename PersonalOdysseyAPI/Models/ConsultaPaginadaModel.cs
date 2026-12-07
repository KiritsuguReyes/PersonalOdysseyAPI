using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PersonalOdysseyAPI.Models;

/// <summary>
/// Parámetros Pagina y Tamano de las consultas paginadas. Se heredan en los modelos de filtro.
/// </summary>
public class ConsultaPaginadaModel
{
    [Range(1, int.MaxValue)]
    public int Pagina { get; set; } = 1;

    [Range(1, 100)]
    public int Tamano { get; set; } = 20;
}

public static class PaginacionExtensions
{
    /// <summary>
    /// Cuenta el total y trae solo la página pedida. La consulta debe venir ordenada.
    /// </summary>
    public static async Task<PaginaModel<T>> PaginarAsync<T>(
        this IQueryable<T> query, ConsultaPaginadaModel consulta, CancellationToken ct)
    {
        var pagina = Math.Max(consulta.Pagina, 1);
        var tamano = Math.Clamp(consulta.Tamano, 1, 100);

        var total = await query.CountAsync(ct);
        var items = await query.Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);

        return new PaginaModel<T> { Pagina = pagina, Tamano = tamano, Items = items, Total = total };
    }

    /// <summary>
    /// Pagina una lista ya cargada en memoria.
    /// </summary>
    public static PaginaModel<T> Paginar<T>(this IEnumerable<T> lista, ConsultaPaginadaModel consulta)
    {
        var pagina = Math.Max(consulta.Pagina, 1);
        var tamano = Math.Clamp(consulta.Tamano, 1, 100);
        var todos = lista as IList<T> ?? lista.ToList();

        return new PaginaModel<T>
        {
            Pagina = pagina,
            Tamano = tamano,
            Total = todos.Count,
            Items = todos.Skip((pagina - 1) * tamano).Take(tamano).ToList()
        };
    }
}
