using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Intentos, autorizaciones, cobros y reembolsos simulados de las reservas.
/// </summary>
public partial class Pago
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Reserva a la que corresponde el intento de pago.
    /// </summary>
    public int ReservaId { get; set; }

    /// <summary>
    /// Importe del intento de pago, en la moneda de la reserva.
    /// </summary>
    public decimal Monto { get; set; }

    /// <summary>
    /// Estado actual del intento de pago simulado.
    /// </summary>
    public int EstadoPagoId { get; set; }

    /// <summary>
    /// Importe acumulado devuelto para este pago simulado.
    /// </summary>
    public decimal MontoReembolsado { get; set; }

    /// <summary>
    /// Referencia única asignada por el simulador al intento de pago, si existe.
    /// </summary>
    public string? ReferenciaSimulada { get; set; }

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

    public virtual EstadosPago EstadoPago { get; set; } = null!;

    public virtual Reserva Reserva { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
