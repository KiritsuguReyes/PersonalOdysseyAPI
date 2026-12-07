using System;
using System.Collections.Generic;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

/// <summary>
/// Cuentas de acceso para clientes y empleados.
/// </summary>
public partial class Usuario
{
    /// <summary>
    /// Identificador interno del registro, generado por PostgreSQL.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Correo utilizado para iniciar sesión. Su comparación de unicidad ignora mayúsculas.
    /// </summary>
    public string Correo { get; set; } = null!;

    /// <summary>
    /// Hash de la contraseña creado por el mecanismo de autenticación.
    /// </summary>
    public string ContrasenaHash { get; set; } = null!;

    /// <summary>
    /// Tipo de cuenta asociado, tomado del catálogo de tipos de usuario.
    /// </summary>
    public int TipoUsuarioId { get; set; }

    /// <summary>
    /// Indica si la cuenta está habilitada para iniciar sesión.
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

    public virtual ICollection<CategoriasCliente> CategoriasClienteUsuarioCreacions { get; set; } = new List<CategoriasCliente>();

    public virtual ICollection<CategoriasCliente> CategoriasClienteUsuarioModificacions { get; set; } = new List<CategoriasCliente>();

    public virtual Cliente? ClienteUsuario { get; set; }

    public virtual ICollection<Cliente> ClienteUsuarioCreacions { get; set; } = new List<Cliente>();

    public virtual ICollection<Cliente> ClienteUsuarioModificacions { get; set; } = new List<Cliente>();

    public virtual ICollection<Configuracione> ConfiguracioneUsuarioCreacions { get; set; } = new List<Configuracione>();

    public virtual ICollection<Configuracione> ConfiguracioneUsuarioModificacions { get; set; } = new List<Configuracione>();

    public virtual ICollection<Destino> DestinoUsuarioCreacions { get; set; } = new List<Destino>();

    public virtual ICollection<Destino> DestinoUsuarioModificacions { get; set; } = new List<Destino>();

    public virtual ICollection<DisponibilidadHotel> DisponibilidadHotelUsuarioCreacions { get; set; } = new List<DisponibilidadHotel>();

    public virtual ICollection<DisponibilidadHotel> DisponibilidadHotelUsuarioModificacions { get; set; } = new List<DisponibilidadHotel>();

    public virtual Empleado? EmpleadoUsuario { get; set; }

    public virtual ICollection<Empleado> EmpleadoUsuarioCreacions { get; set; } = new List<Empleado>();

    public virtual ICollection<Empleado> EmpleadoUsuarioModificacions { get; set; } = new List<Empleado>();

    public virtual ICollection<EstadosPago> EstadosPagoUsuarioCreacions { get; set; } = new List<EstadosPago>();

    public virtual ICollection<EstadosPago> EstadosPagoUsuarioModificacions { get; set; } = new List<EstadosPago>();

    public virtual ICollection<EstadosReserva> EstadosReservaUsuarioCreacions { get; set; } = new List<EstadosReserva>();

    public virtual ICollection<EstadosReserva> EstadosReservaUsuarioModificacions { get; set; } = new List<EstadosReserva>();

    public virtual ICollection<EstadosSalidaTransporte> EstadosSalidaTransporteUsuarioCreacions { get; set; } = new List<EstadosSalidaTransporte>();

    public virtual ICollection<EstadosSalidaTransporte> EstadosSalidaTransporteUsuarioModificacions { get; set; } = new List<EstadosSalidaTransporte>();

    public virtual ICollection<EventosReserva> EventosReservaAutorUsuarios { get; set; } = new List<EventosReserva>();

    public virtual ICollection<EventosReserva> EventosReservaUsuarioCreacions { get; set; } = new List<EventosReserva>();

    public virtual ICollection<EventosReserva> EventosReservaUsuarioModificacions { get; set; } = new List<EventosReserva>();

    public virtual ICollection<Hotele> HoteleUsuarioCreacions { get; set; } = new List<Hotele>();

    public virtual ICollection<Hotele> HoteleUsuarioModificacions { get; set; } = new List<Hotele>();

    public virtual ICollection<ImagenesPaquete> ImagenesPaqueteUsuarioCreacions { get; set; } = new List<ImagenesPaquete>();

    public virtual ICollection<ImagenesPaquete> ImagenesPaqueteUsuarioModificacions { get; set; } = new List<ImagenesPaquete>();

    public virtual ICollection<Impuesto> ImpuestoUsuarioCreacions { get; set; } = new List<Impuesto>();

    public virtual ICollection<Impuesto> ImpuestoUsuarioModificacions { get; set; } = new List<Impuesto>();

    public virtual ICollection<ImpuestosReserva> ImpuestosReservaUsuarioCreacions { get; set; } = new List<ImpuestosReserva>();

    public virtual ICollection<ImpuestosReserva> ImpuestosReservaUsuarioModificacions { get; set; } = new List<ImpuestosReserva>();

    public virtual ICollection<Usuario> InverseUsuarioCreacion { get; set; } = new List<Usuario>();

    public virtual ICollection<Usuario> InverseUsuarioModificacion { get; set; } = new List<Usuario>();

    public virtual ICollection<MediosTransporte> MediosTransporteUsuarioCreacions { get; set; } = new List<MediosTransporte>();

    public virtual ICollection<MediosTransporte> MediosTransporteUsuarioModificacions { get; set; } = new List<MediosTransporte>();

    public virtual ICollection<ModalidadesReserva> ModalidadesReservaUsuarioCreacions { get; set; } = new List<ModalidadesReserva>();

    public virtual ICollection<ModalidadesReserva> ModalidadesReservaUsuarioModificacions { get; set; } = new List<ModalidadesReserva>();

    public virtual ICollection<Moneda> MonedaUsuarioCreacions { get; set; } = new List<Moneda>();

    public virtual ICollection<Moneda> MonedaUsuarioModificacions { get; set; } = new List<Moneda>();

    public virtual ICollection<Notificacione> NotificacioneUsuarioCreacions { get; set; } = new List<Notificacione>();

    public virtual ICollection<Notificacione> NotificacioneUsuarioModificacions { get; set; } = new List<Notificacione>();

    public virtual ICollection<Oferta> OfertaUsuarioCreacions { get; set; } = new List<Oferta>();

    public virtual ICollection<Oferta> OfertaUsuarioModificacions { get; set; } = new List<Oferta>();

    public virtual ICollection<OpcionesPaquete> OpcionesPaqueteUsuarioCreacions { get; set; } = new List<OpcionesPaquete>();

    public virtual ICollection<OpcionesPaquete> OpcionesPaqueteUsuarioModificacions { get; set; } = new List<OpcionesPaquete>();

    public virtual ICollection<OrigenesEventoReserva> OrigenesEventoReservaUsuarioCreacions { get; set; } = new List<OrigenesEventoReserva>();

    public virtual ICollection<OrigenesEventoReserva> OrigenesEventoReservaUsuarioModificacions { get; set; } = new List<OrigenesEventoReserva>();

    public virtual ICollection<Pago> PagoUsuarioCreacions { get; set; } = new List<Pago>();

    public virtual ICollection<Pago> PagoUsuarioModificacions { get; set; } = new List<Pago>();

    public virtual ICollection<Paquete> PaqueteUsuarioCreacions { get; set; } = new List<Paquete>();

    public virtual ICollection<Paquete> PaqueteUsuarioModificacions { get; set; } = new List<Paquete>();

    public virtual ICollection<PlanesHotel> PlanesHotelUsuarioCreacions { get; set; } = new List<PlanesHotel>();

    public virtual ICollection<PlanesHotel> PlanesHotelUsuarioModificacions { get; set; } = new List<PlanesHotel>();

    public virtual ICollection<Reserva> ReservaUsuarioCreacions { get; set; } = new List<Reserva>();

    public virtual ICollection<Reserva> ReservaUsuarioModificacions { get; set; } = new List<Reserva>();

    public virtual ICollection<Role> RoleUsuarioCreacions { get; set; } = new List<Role>();

    public virtual ICollection<Role> RoleUsuarioModificacions { get; set; } = new List<Role>();

    public virtual ICollection<SalidasPaquete> SalidasPaqueteUsuarioCreacions { get; set; } = new List<SalidasPaquete>();

    public virtual ICollection<SalidasPaquete> SalidasPaqueteUsuarioModificacions { get; set; } = new List<SalidasPaquete>();

    public virtual ICollection<SalidasTransporte> SalidasTransporteUsuarioCreacions { get; set; } = new List<SalidasTransporte>();

    public virtual ICollection<SalidasTransporte> SalidasTransporteUsuarioModificacions { get; set; } = new List<SalidasTransporte>();

    public virtual ICollection<ServiciosTransporte> ServiciosTransporteUsuarioCreacions { get; set; } = new List<ServiciosTransporte>();

    public virtual ICollection<ServiciosTransporte> ServiciosTransporteUsuarioModificacions { get; set; } = new List<ServiciosTransporte>();

    public virtual TiposUsuario TipoUsuario { get; set; } = null!;

    public virtual ICollection<TiposAlimentacion> TiposAlimentacionUsuarioCreacions { get; set; } = new List<TiposAlimentacion>();

    public virtual ICollection<TiposAlimentacion> TiposAlimentacionUsuarioModificacions { get; set; } = new List<TiposAlimentacion>();

    public virtual ICollection<TiposEventoReserva> TiposEventoReservaUsuarioCreacions { get; set; } = new List<TiposEventoReserva>();

    public virtual ICollection<TiposEventoReserva> TiposEventoReservaUsuarioModificacions { get; set; } = new List<TiposEventoReserva>();

    public virtual ICollection<TiposOpcionPaquete> TiposOpcionPaqueteUsuarioCreacions { get; set; } = new List<TiposOpcionPaquete>();

    public virtual ICollection<TiposOpcionPaquete> TiposOpcionPaqueteUsuarioModificacions { get; set; } = new List<TiposOpcionPaquete>();

    public virtual ICollection<TiposUsuario> TiposUsuarioUsuarioCreacions { get; set; } = new List<TiposUsuario>();

    public virtual ICollection<TiposUsuario> TiposUsuarioUsuarioModificacions { get; set; } = new List<TiposUsuario>();

    public virtual Usuario? UsuarioCreacion { get; set; }

    public virtual Usuario? UsuarioModificacion { get; set; }
}
