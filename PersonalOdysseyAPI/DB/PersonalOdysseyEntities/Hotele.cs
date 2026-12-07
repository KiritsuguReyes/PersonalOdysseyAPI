using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Hoteles con los que puede trabajar la agencia.
/// </summary>
public partial class Hotele
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Lugar en el que se encuentra el hotel.
    /// </summary>
    public int DestinoId { get; set; }

    /// <summary>
    /// Nombre comercial del hotel.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Dirección física o referencia de ubicación del hotel.
    /// </summary>
    public string? Direccion { get; set; }

    /// <summary>
    /// Información de contacto para coordinar con el hotel.
    /// </summary>
    public string? Contacto { get; set; }

    /// <summary>
    /// Indica si el hotel está habilitado en el catálogo.
    /// </summary>
    public bool Activo { get; set; }

    /// <summary>
    /// Fecha y hora local de Honduras en que PostgreSQL creó el registro.
    /// </summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>
    /// Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.
    /// </summary>
    public int? UsuarioCreacionId { get; set; }

    /// <summary>
    /// Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.
    /// </summary>
    public int? UsuarioModificacionId { get; set; }

    /// <summary>
    /// Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.
    /// </summary>
    public DateTime? FechaModificacion { get; set; }

    /// <summary>
    /// Indica si el registro está eliminado de forma lógica.
    /// </summary>
    public bool Eliminado { get; set; }

    public virtual Destino Destino { get; set; } = null!;

    public virtual ICollection<DisponibilidadHotel> DisponibilidadHotels { get; set; } = new List<DisponibilidadHotel>();

    public virtual ICollection<PlanesHotel> PlanesHotels { get; set; } = new List<PlanesHotel>();

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
