using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

public partial class ResumenImportesReserva
{
    /// <summary>
    /// Identificador de la reserva.
    /// </summary>
    public int? ReservaId { get; set; }

    /// <summary>
    /// Precio de los servicios después de descuentos y antes de sumar cargos fiscales separados.
    /// </summary>
    public decimal? Subtotal { get; set; }

    /// <summary>
    /// Suma de los tributos después de descontar las exoneraciones, incluidos los que ya forman parte del precio.
    /// </summary>
    public decimal? TotalImpuestos { get; set; }

    /// <summary>
    /// Suma de los impuestos que se agregan al subtotal.
    /// </summary>
    public decimal? ImpuestosPorSumar { get; set; }

    /// <summary>
    /// Importe de la reserva que se usa para conciliar el pago, en la moneda de la reserva.
    /// </summary>
    public decimal? TotalAPagar { get; set; }

    /// <summary>
    /// Suma de los importes de tributo que se dejaron de cobrar por exoneración.
    /// </summary>
    public decimal? TotalExonerado { get; set; }
}
