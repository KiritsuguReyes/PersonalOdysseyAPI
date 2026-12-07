using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Imágenes que el cliente puede recorrer en el carrusel de un paquete.
/// </summary>
public partial class ImagenesPaquete
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Paquete al que pertenece la imagen.
    /// </summary>
    public int PaqueteId { get; set; }

    /// <summary>
    /// URL o clave del archivo en el servicio de almacenamiento.
    /// </summary>
    public string ReferenciaArchivo { get; set; } = null!;

    /// <summary>
    /// Texto que describe la imagen para lectores de pantalla.
    /// </summary>
    public string? TextoAlternativo { get; set; }

    /// <summary>
    /// Posición de la imagen dentro del carrusel.
    /// </summary>
    public int Orden { get; set; }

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

    public virtual Paquete Paquete { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
