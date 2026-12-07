using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Historial de decisiones, cambios y contingencias de cada reserva.
/// </summary>
public partial class EventosReserva
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Reserva a la que corresponde el evento.
    /// </summary>
    public int ReservaId { get; set; }

    /// <summary>
    /// Tipo de acontecimiento registrado en el historial.
    /// </summary>
    public int TipoEventoReservaId { get; set; }

    /// <summary>
    /// Indica si el evento se originó en el cliente, un empleado o el sistema.
    /// </summary>
    public int OrigenEventoReservaId { get; set; }

    /// <summary>
    /// Cuenta de la persona que originó el evento. Vacía para eventos del sistema.
    /// </summary>
    public int? AutorUsuarioId { get; set; }

    /// <summary>
    /// Razón registrada para el evento, por ejemplo el motivo de la cancelación.
    /// </summary>
    public string? Motivo { get; set; }

    /// <summary>
    /// Descripción de la solución, decisión o acción tomada a raíz del evento.
    /// </summary>
    public string? AccionTomada { get; set; }

    /// <summary>
    /// Datos adicionales en JSON, por ejemplo el itinerario anterior y el actualizado.
    /// </summary>
    public string Detalle { get; set; } = null!;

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

    public virtual Usuario? AutorUsuario { get; set; }

    public virtual OrigenesEventoReserva OrigenEventoReserva { get; set; } = null!;

    public virtual Reserva Reserva { get; set; } = null!;

    public virtual TiposEventoReserva TipoEventoReserva { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
