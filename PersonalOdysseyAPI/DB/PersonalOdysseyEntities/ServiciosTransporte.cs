using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Rutas ofrecidas por los operadores de transporte de la agencia.
/// </summary>
public partial class ServiciosTransporte
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Lugar desde el que parte el servicio.
    /// </summary>
    public int OrigenId { get; set; }

    /// <summary>
    /// Lugar al que llega el servicio.
    /// </summary>
    public int DestinoId { get; set; }

    /// <summary>
    /// Nombre de la empresa o persona operadora del servicio.
    /// </summary>
    public string Operador { get; set; } = null!;

    /// <summary>
    /// Medio utilizado por el servicio, por ejemplo marítimo.
    /// </summary>
    public int MedioTransporteId { get; set; }

    /// <summary>
    /// Información para contactar al operador.
    /// </summary>
    public string? Contacto { get; set; }

    /// <summary>
    /// Indica si el servicio de transporte está habilitado en el catálogo.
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

    public virtual MediosTransporte MedioTransporte { get; set; } = null!;

    public virtual Destino Origen { get; set; } = null!;

    public virtual ICollection<SalidasTransporte> SalidasTransportes { get; set; } = new List<SalidasTransporte>();

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
