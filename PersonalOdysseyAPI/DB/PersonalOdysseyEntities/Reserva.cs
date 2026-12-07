using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Solicitudes de viaje con sus servicios elegidos, precios y datos de aprobación.
/// </summary>
public partial class Reserva
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Cliente que solicitó la reserva.
    /// </summary>
    public int ClienteId { get; set; }

    /// <summary>
    /// Registro Tributario Nacional de la persona o entidad a cuyo nombre se realiza la compra. Puede quedar vacío cuando no corresponde registrarlo.
    /// </summary>
    public string? RtnComprador { get; set; }

    /// <summary>
    /// Modalidad con la que se seleccionaron los servicios del viaje.
    /// </summary>
    public int ModalidadReservaId { get; set; }

    /// <summary>
    /// Salida publicada que se usó como base. Vacía para viajes armados desde cero.
    /// </summary>
    public int? SalidaPaqueteId { get; set; }

    /// <summary>
    /// Hotel elegido para la estancia.
    /// </summary>
    public int HotelId { get; set; }

    /// <summary>
    /// Plan de hospedaje elegido en el hotel de la reserva.
    /// </summary>
    public int PlanHotelId { get; set; }

    /// <summary>
    /// Fecha de entrada al hotel.
    /// </summary>
    public DateTime Entrada { get; set; }

    /// <summary>
    /// Fecha de salida del hotel.
    /// </summary>
    public DateTime Salida { get; set; }

    /// <summary>
    /// Salida elegida para el tramo de ida.
    /// </summary>
    public int TransporteIdaId { get; set; }

    /// <summary>
    /// Salida elegida para el tramo de regreso.
    /// </summary>
    public int TransporteVueltaId { get; set; }

    /// <summary>
    /// Cantidad de personas incluidas en la reserva.
    /// </summary>
    public int Viajeros { get; set; }

    /// <summary>
    /// Cantidad de habitaciones solicitadas para la estancia.
    /// </summary>
    public int Habitaciones { get; set; }

    /// <summary>
    /// Oferta aplicada al precio de la reserva, si corresponde.
    /// </summary>
    public int? OfertaId { get; set; }

    /// <summary>
    /// Precio por viajero antes de aplicar la promoción.
    /// </summary>
    public decimal PrecioBrutoPersona { get; set; }

    /// <summary>
    /// Importe descontado a cada viajero en esta reserva.
    /// </summary>
    public decimal DescuentoPersona { get; set; }

    /// <summary>
    /// Precio por viajero calculado como precio bruto menos descuento.
    /// </summary>
    public decimal? PrecioFinalPersona { get; set; }

    /// <summary>
    /// Precio final por viajero multiplicado por la cantidad de viajeros, antes de agregar cargos fiscales separados. Para cobrar, consultar resumen_importes_reserva.total_a_pagar.
    /// </summary>
    public decimal? Total { get; set; }

    /// <summary>
    /// Moneda en la que se registraron los importes de la reserva.
    /// </summary>
    public int MonedaId { get; set; }

    /// <summary>
    /// Estado actual de la solicitud o del viaje.
    /// </summary>
    public int EstadoReservaId { get; set; }

    /// <summary>
    /// Fecha y hora local de Honduras en que PostgreSQL creó el registro.
    /// </summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>
    /// Fecha y hora límite para que la agencia decida sobre la solicitud.
    /// </summary>
    public DateTime VenceEn { get; set; }

    /// <summary>
    /// Fecha y hora en que la agencia registró la confirmación del hotel.
    /// </summary>
    public DateTime? HotelConfirmadoEn { get; set; }

    /// <summary>
    /// Fecha y hora en que la agencia registró la confirmación del transporte.
    /// </summary>
    public DateTime? TransporteConfirmadoEn { get; set; }

    /// <summary>
    /// Empleado que atendió o tomó la decisión sobre la solicitud.
    /// </summary>
    public int? AgenteId { get; set; }

    /// <summary>
    /// Fecha y hora en que se registró la decisión sobre la solicitud.
    /// </summary>
    public DateTime? DecididaEn { get; set; }

    /// <summary>
    /// Copia del texto de los términos aceptados al solicitar la reserva.
    /// </summary>
    public string TerminosAceptados { get; set; } = null!;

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

    public virtual Empleado? Agente { get; set; }

    public virtual Cliente Cliente { get; set; } = null!;

    public virtual EstadosReserva EstadoReserva { get; set; } = null!;

    public virtual ICollection<EventosReserva> EventosReservas { get; set; } = new List<EventosReserva>();

    public virtual Hotele Hotel { get; set; } = null!;

    public virtual ICollection<ImpuestosReserva> ImpuestosReservas { get; set; } = new List<ImpuestosReserva>();

    public virtual ModalidadesReserva ModalidadReserva { get; set; } = null!;

    public virtual Moneda Moneda { get; set; } = null!;

    public virtual ICollection<Notificacione> Notificaciones { get; set; } = new List<Notificacione>();

    public virtual Oferta? Oferta { get; set; }

    public virtual ICollection<Pago> Pagos { get; set; } = new List<Pago>();

    public virtual PlanesHotel PlanesHotel { get; set; } = null!;

    public virtual SalidasPaquete? SalidaPaquete { get; set; }

    public virtual SalidasTransporte TransporteIda { get; set; } = null!;

    public virtual SalidasTransporte TransporteVuelta { get; set; } = null!;

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
