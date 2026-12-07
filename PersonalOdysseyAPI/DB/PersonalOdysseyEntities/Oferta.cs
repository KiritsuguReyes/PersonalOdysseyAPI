using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Promociones con vigencia para un paquete o una salida específica.
/// </summary>
public partial class Oferta
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Nombre comercial de la promoción.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Paquete al que aplica una promoción general.
    /// </summary>
    public int? PaqueteId { get; set; }

    /// <summary>
    /// Salida a la que aplica una promoción específica.
    /// </summary>
    public int? SalidaPaqueteId { get; set; }

    /// <summary>
    /// Cantidad mínima de viajeros de la misma reserva para aplicar la promoción.
    /// </summary>
    public int MinimoViajeros { get; set; }

    /// <summary>
    /// Importe en lempiras que se descuenta por viajero.
    /// </summary>
    public decimal DescuentoPersona { get; set; }

    /// <summary>
    /// Fecha y hora de inicio de la promoción.
    /// </summary>
    public DateTime VigenteDesde { get; set; }

    /// <summary>
    /// Fecha y hora de fin de la promoción.
    /// </summary>
    public DateTime VigenteHasta { get; set; }

    /// <summary>
    /// Indica si la agencia habilitó la promoción.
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

    public virtual Paquete? Paquete { get; set; }

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();

    public virtual SalidasPaquete? SalidaPaquete { get; set; }

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
