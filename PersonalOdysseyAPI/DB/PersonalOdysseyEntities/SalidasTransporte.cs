using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Viajes programados de cada servicio de transporte y su inventario de asientos.
/// </summary>
public partial class SalidasTransporte
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Servicio o ruta a la que pertenece la salida.
    /// </summary>
    public int ServicioId { get; set; }

    /// <summary>
    /// Fecha y hora programadas de partida.
    /// </summary>
    public DateTime SaleEn { get; set; }

    /// <summary>
    /// Fecha y hora programadas de llegada.
    /// </summary>
    public DateTime LlegaEn { get; set; }

    /// <summary>
    /// Tarifa en lempiras por asiento.
    /// </summary>
    public decimal TarifaPersona { get; set; }

    /// <summary>
    /// Cantidad total de asientos asignados a la agencia para esa salida.
    /// </summary>
    public int CupoAgencia { get; set; }

    /// <summary>
    /// Asientos apartados o comprometidos dentro del cupo de la agencia.
    /// </summary>
    public int AsientosOcupados { get; set; }

    /// <summary>
    /// Estado operativo de la salida de transporte.
    /// </summary>
    public int EstadoSalidaTransporteId { get; set; }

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

    public virtual EstadosSalidaTransporte EstadoSalidaTransporte { get; set; } = null!;

    public virtual ICollection<OpcionesPaquete> OpcionesPaquetes { get; set; } = new List<OpcionesPaquete>();

    public virtual ICollection<Reserva> ReservaTransporteIda { get; set; } = new List<Reserva>();

    public virtual ICollection<Reserva> ReservaTransporteVuelta { get; set; } = new List<Reserva>();

    public virtual ICollection<SalidasPaquete> SalidasPaqueteTransporteIda { get; set; } = new List<SalidasPaquete>();

    public virtual ICollection<SalidasPaquete> SalidasPaqueteTransporteVuelta { get; set; } = new List<SalidasPaquete>();

    public virtual ServiciosTransporte Servicio { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
