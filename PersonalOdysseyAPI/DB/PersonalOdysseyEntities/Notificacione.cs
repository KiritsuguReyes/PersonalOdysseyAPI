using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Avisos que aparecen en la campana del cliente.
/// </summary>
public partial class Notificacione
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Cliente destinatario de la notificación.
    /// </summary>
    public int ClienteId { get; set; }

    /// <summary>
    /// Reserva que se abre al consultar el aviso.
    /// </summary>
    public int ReservaId { get; set; }

    /// <summary>
    /// Texto que se muestra al cliente.
    /// </summary>
    public string Mensaje { get; set; } = null!;

    /// <summary>
    /// Fecha y hora en que el aviso quedó disponible para el cliente.
    /// </summary>
    public DateTime EnviadaEn { get; set; }

    /// <summary>
    /// Fecha y hora de lectura. Vacía mientras el aviso siga sin leer.
    /// </summary>
    public DateTime? LeidaEn { get; set; }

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

    public virtual Reserva Reserva { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
