using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Lugares que pueden funcionar como origen o destino de un viaje.
/// </summary>
public partial class Destino
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Nombre del lugar o localidad.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Departamento de Honduras en el que se ubica el lugar.
    /// </summary>
    public string Departamento { get; set; } = null!;

    /// <summary>
    /// Indica si el lugar está habilitado para el catálogo de viajes.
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

    public virtual ICollection<Hotele> Hoteles { get; set; } = new List<Hotele>();

    public virtual ICollection<Paquete> Paquetes { get; set; } = new List<Paquete>();

    public virtual ICollection<ServiciosTransporte> ServiciosTransporteDestinos { get; set; } = new List<ServiciosTransporte>();

    public virtual ICollection<ServiciosTransporte> ServiciosTransporteOrigens { get; set; } = new List<ServiciosTransporte>();

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
