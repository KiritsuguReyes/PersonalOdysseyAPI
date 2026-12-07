using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Inventario de habitaciones asignado a la agencia por hotel y noche.
/// </summary>
public partial class DisponibilidadHotel
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Hotel al que corresponde la disponibilidad.
    /// </summary>
    public int HotelId { get; set; }

    /// <summary>
    /// Fecha local que identifica la noche de hospedaje. Se registra a las 00:00.
    /// </summary>
    public DateTime Noche { get; set; }

    /// <summary>
    /// Cantidad total de habitaciones asignadas a la agencia para esa noche.
    /// </summary>
    public int CupoAgencia { get; set; }

    /// <summary>
    /// Habitaciones apartadas o comprometidas dentro del cupo de la agencia.
    /// </summary>
    public int HabitacionesOcupadas { get; set; }

    /// <summary>
    /// Indica si la agencia dejó de aceptar nuevos apartados para esa noche.
    /// </summary>
    public bool Cerrado { get; set; }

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

    public virtual Hotele Hotel { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
