using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Plantillas de viajes que la agencia puede publicar para distintas fechas.
/// </summary>
public partial class Paquete
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Destino principal del paquete.
    /// </summary>
    public int DestinoId { get; set; }

    /// <summary>
    /// Nombre comercial visible en el catálogo.
    /// </summary>
    public string Nombre { get; set; } = null!;

    /// <summary>
    /// Resumen de la experiencia y lo que suele incluir el paquete.
    /// </summary>
    public string? Descripcion { get; set; }

    /// <summary>
    /// Cantidad de noches prevista en el paquete base.
    /// </summary>
    public int NochesBase { get; set; }

    /// <summary>
    /// Indica si el paquete permite cambios.
    /// </summary>
    public bool Personalizable { get; set; }

    /// <summary>
    /// Indica si el paquete puede mostrarse en el catálogo del cliente.
    /// </summary>
    public bool Publicado { get; set; }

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

    public virtual ICollection<ImagenesPaquete> ImagenesPaquetes { get; set; } = new List<ImagenesPaquete>();

    public virtual ICollection<Oferta> Oferta { get; set; } = new List<Oferta>();

    public virtual ICollection<SalidasPaquete> SalidasPaquetes { get; set; } = new List<SalidasPaquete>();

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
