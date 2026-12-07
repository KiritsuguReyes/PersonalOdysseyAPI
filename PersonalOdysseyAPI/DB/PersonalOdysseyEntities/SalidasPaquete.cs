using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Fechas y servicios base asociados a un paquete concreto.
/// </summary>
public partial class SalidasPaquete
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Paquete del catálogo que se ofrece en estas fechas.
    /// </summary>
    public int PaqueteId { get; set; }

    /// <summary>
    /// Fecha de entrada al hotel incluido.
    /// </summary>
    public DateTime Entrada { get; set; }

    /// <summary>
    /// Fecha de salida del hotel incluido.
    /// </summary>
    public DateTime Salida { get; set; }

    /// <summary>
    /// Plan de hotel incluido en el precio base.
    /// </summary>
    public int PlanHotelId { get; set; }

    /// <summary>
    /// Salida de transporte de ida incluida en el paquete base.
    /// </summary>
    public int TransporteIdaId { get; set; }

    /// <summary>
    /// Salida de transporte de vuelta incluida en el paquete base.
    /// </summary>
    public int TransporteVueltaId { get; set; }

    /// <summary>
    /// Precio base en lempiras por viajero antes de cambios y descuentos.
    /// </summary>
    public decimal PrecioBasePersona { get; set; }

    /// <summary>
    /// Indica si la salida está publicada para su consulta.
    /// </summary>
    public bool Publicada { get; set; }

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

    public virtual ICollection<Oferta> Oferta { get; set; } = new List<Oferta>();

    public virtual ICollection<OpcionesPaquete> OpcionesPaquetes { get; set; } = new List<OpcionesPaquete>();

    public virtual Paquete Paquete { get; set; } = null!;

    public virtual PlanesHotel PlanHotel { get; set; } = null!;

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();

    public virtual SalidasTransporte TransporteIda { get; set; } = null!;

    public virtual SalidasTransporte TransporteVuelta { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
