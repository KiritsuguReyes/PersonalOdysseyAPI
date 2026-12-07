using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Planes de hospedaje y alimentación que ofrece cada hotel.
/// </summary>
public partial class PlanesHotel
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Hotel que ofrece el plan.
    /// </summary>
    public int HotelId { get; set; }

    /// <summary>
    /// Nombre del plan de hospedaje.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Tipo de alimentación incluida en el plan.
    /// </summary>
    public int TipoAlimentacionId { get; set; }

    /// <summary>
    /// Detalle de lo que incluye el plan de hospedaje.
    /// </summary>
    public string? Descripcion { get; set; }

    /// <summary>
    /// Tarifa en lempiras por habitación y noche para este plan.
    /// </summary>
    public decimal TarifaNoche { get; set; }

    /// <summary>
    /// Fecha de inicio de vigencia del plan.
    /// </summary>
    public DateTime VigenteDesde { get; set; }

    /// <summary>
    /// Última fecha de vigencia, si tiene un fin definido.
    /// </summary>
    public DateTime? VigenteHasta { get; set; }

    /// <summary>
    /// Indica si el plan puede ofrecerse a los clientes.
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

    public virtual Hotele Hotel { get; set; } = null!;

    public virtual ICollection<OpcionesPaquete> OpcionesPaquetes { get; set; } = new List<OpcionesPaquete>();

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();

    public virtual ICollection<SalidasPaquete> SalidasPaquetes { get; set; } = new List<SalidasPaquete>();

    public virtual TiposAlimentacion TipoAlimentacion { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
