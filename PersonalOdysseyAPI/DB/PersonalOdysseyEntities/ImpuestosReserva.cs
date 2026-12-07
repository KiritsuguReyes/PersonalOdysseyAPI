using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Desglose de impuestos de una reserva por concepto, con la base, tasa e importe que se aplicaron.
/// </summary>
public partial class ImpuestosReserva
{
    /// <summary>
    /// Identificador interno del renglón fiscal, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Reserva a la que corresponde el cargo o impuesto incluido.
    /// </summary>
    public int ReservaId { get; set; }

    /// <summary>
    /// Impuesto o tasa de origen según el catálogo.
    /// </summary>
    public int ImpuestoId { get; set; }

    /// <summary>
    /// Descripción del servicio que da origen al cargo, por ejemplo el alojamiento.
    /// </summary>
    public string Concepto { get; set; } = null!;

    /// <summary>
    /// Importe del servicio sobre el que se calculó el tributo, en la moneda de la reserva.
    /// </summary>
    public decimal BaseImponible { get; set; }

    /// <summary>
    /// Porcentaje aplicado a este renglón. Conserva su valor si cambia el catálogo.
    /// </summary>
    public decimal TasaPorcentaje { get; set; }

    /// <summary>
    /// Monto del tributo calculado antes de exoneraciones, en la moneda de la reserva.
    /// </summary>
    public decimal Importe { get; set; }

    /// <summary>
    /// Parte del tributo que se deja de cobrar, en la moneda de la reserva. C# la registra tras verificar el respaldo aplicable.
    /// </summary>
    public decimal ImporteExonerado { get; set; }

    /// <summary>
    /// Número de la Orden de Compra Exenta (OCE) que ampara el cargo, cuando corresponda.
    /// </summary>
    public string? NumeroOrdenCompraExenta { get; set; }

    /// <summary>
    /// Número de la resolución de exoneración emitida por SEFIN, cuando corresponda.
    /// </summary>
    public string? NumeroResolucionExoneracion { get; set; }

    /// <summary>
    /// Indica que el tributo después de la exoneración ya forma parte del precio de los servicios.
    /// </summary>
    public bool IncluidoEnSubtotal { get; set; }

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

    public virtual Impuesto Impuesto { get; set; } = null!;

    public virtual Reserva Reserva { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
