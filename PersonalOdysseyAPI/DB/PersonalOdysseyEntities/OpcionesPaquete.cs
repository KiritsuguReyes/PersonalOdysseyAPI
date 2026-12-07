using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Cambios que se pueden ofrecer sobre los servicios base de una salida.
/// </summary>
public partial class OpcionesPaquete
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Salida del paquete a la que aplica la opción.
    /// </summary>
    public int SalidaPaqueteId { get; set; }

    /// <summary>
    /// Tipo de cambio que representa esta opción.
    /// </summary>
    public int TipoOpcionPaqueteId { get; set; }

    /// <summary>
    /// Plan alternativo cuando la opción cambia el hospedaje o la alimentación.
    /// </summary>
    public int? PlanHotelId { get; set; }

    /// <summary>
    /// Viaje alternativo cuando la opción cambia el transporte de ida o de vuelta.
    /// </summary>
    public int? SalidaTransporteId { get; set; }

    /// <summary>
    /// Cantidad de noches que agrega una opción de extensión.
    /// </summary>
    public int? NochesAdicionales { get; set; }

    /// <summary>
    /// Ajuste en lempiras por viajero al seleccionar la opción. Puede aumentar o reducir el precio.
    /// </summary>
    public decimal AjustePersona { get; set; }

    /// <summary>
    /// Indica si la opción está habilitada para seleccionarse.
    /// </summary>
    public bool Activa { get; set; }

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

    public virtual PlanesHotel? PlanHotel { get; set; }

    public virtual SalidasPaquete SalidaPaquete { get; set; } = null!;

    public virtual SalidasTransporte? SalidaTransporte { get; set; }

    public virtual TiposOpcionPaquete TipoOpcionPaquete { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
