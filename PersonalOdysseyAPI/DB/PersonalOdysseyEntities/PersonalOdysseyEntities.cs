using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

public partial class PersonalOdysseyEntities : DbContext
{
    public PersonalOdysseyEntities(DbContextOptions<PersonalOdysseyEntities> options)
        : base(options)
    {
    }

    public virtual DbSet<CategoriasCliente> CategoriasClientes { get; set; }

    public virtual DbSet<Cliente> Clientes { get; set; }

    public virtual DbSet<Configuracione> Configuraciones { get; set; }

    public virtual DbSet<Destino> Destinos { get; set; }

    public virtual DbSet<DisponibilidadHotel> DisponibilidadHotels { get; set; }

    public virtual DbSet<Empleado> Empleados { get; set; }

    public virtual DbSet<EstadosPago> EstadosPagos { get; set; }

    public virtual DbSet<EstadosReserva> EstadosReservas { get; set; }

    public virtual DbSet<EstadosSalidaTransporte> EstadosSalidaTransportes { get; set; }

    public virtual DbSet<EventosReserva> EventosReservas { get; set; }

    public virtual DbSet<Hotele> Hoteles { get; set; }

    public virtual DbSet<ImagenesPaquete> ImagenesPaquetes { get; set; }

    public virtual DbSet<Impuesto> Impuestos { get; set; }

    public virtual DbSet<ImpuestosReserva> ImpuestosReservas { get; set; }

    public virtual DbSet<MediosTransporte> MediosTransportes { get; set; }

    public virtual DbSet<ModalidadesReserva> ModalidadesReservas { get; set; }

    public virtual DbSet<Moneda> Monedas { get; set; }

    public virtual DbSet<Notificacione> Notificaciones { get; set; }

    public virtual DbSet<Oferta> Ofertas { get; set; }

    public virtual DbSet<OpcionesPaquete> OpcionesPaquetes { get; set; }

    public virtual DbSet<OrigenesEventoReserva> OrigenesEventoReservas { get; set; }

    public virtual DbSet<Pago> Pagos { get; set; }

    public virtual DbSet<Paquete> Paquetes { get; set; }

    public virtual DbSet<PlanesHotel> PlanesHotels { get; set; }

    public virtual DbSet<Reserva> Reservas { get; set; }

    public virtual DbSet<ResumenImportesReserva> ResumenImportesReservas { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<SalidasPaquete> SalidasPaquetes { get; set; }

    public virtual DbSet<SalidasTransporte> SalidasTransportes { get; set; }

    public virtual DbSet<ServiciosTransporte> ServiciosTransportes { get; set; }

    public virtual DbSet<TiposAlimentacion> TiposAlimentacions { get; set; }

    public virtual DbSet<TiposEventoReserva> TiposEventoReservas { get; set; }

    public virtual DbSet<TiposOpcionPaquete> TiposOpcionPaquetes { get; set; }

    public virtual DbSet<TiposUsuario> TiposUsuarios { get; set; }

    public virtual DbSet<Usuario> Usuarios { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CategoriasCliente>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("categorias_cliente_pkey");

            entity.ToTable("categorias_cliente", "personal_odyssey_cuentas", tb => tb.HasComment("Categorías internas de cliente, como Normal o VIP."));

            entity.HasIndex(e => e.Codigo, "categorias_cliente_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "categorias_cliente_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.CategoriasClienteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("categorias_cliente_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.CategoriasClienteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("categorias_cliente_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("clientes_pkey");

            entity.ToTable("clientes", "personal_odyssey_cuentas", tb => tb.HasComment("Perfiles de las personas que solicitan viajes."));

            entity.HasIndex(e => e.UsuarioId, "clientes_usuario_id_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.CategoriaClienteId)
                .HasComment("Categoría interna asignada al cliente.")
                .HasColumnName("categoria_cliente_id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre completo del cliente.")
                .HasColumnName("nombre");
            entity.Property(e => e.Telefono)
                .HasComment("Número de contacto del cliente, si lo proporciona.")
                .HasColumnName("telefono");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioId)
                .HasComment("Cuenta de acceso vinculada al perfil del cliente.")
                .HasColumnName("usuario_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.CategoriaCliente).WithMany(p => p.Clientes)
                .HasForeignKey(d => d.CategoriaClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("clientes_categoria_cliente_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ClienteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("clientes_usuario_creacion_id_fkey");

            entity.HasOne(d => d.Usuario).WithOne(p => p.ClienteUsuario)
                .HasForeignKey<Cliente>(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("clientes_usuario_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ClienteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("clientes_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Configuracione>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("configuraciones_pkey");

            entity.ToTable("configuraciones", "personal_odyssey_configuracion", tb => tb.HasComment("Parámetros y textos administrables de la aplicación."));

            entity.HasIndex(e => e.Clave, "configuraciones_clave_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Clave)
                .HasComment("Identificador estable del parámetro, por ejemplo plazo_aprobacion_minutos.")
                .HasColumnName("clave");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");
            entity.Property(e => e.Valor)
                .HasComment("Contenido del parámetro. La aplicación interpreta su formato según la clave.")
                .HasColumnName("valor");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ConfiguracioneUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("configuraciones_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ConfiguracioneUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("configuraciones_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Destino>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("destinos_pkey");

            entity.ToTable("destinos", "personal_odyssey_catalogo", tb => tb.HasComment("Lugares que pueden funcionar como origen o destino de un viaje."));

            entity.HasIndex(e => new { e.Nombre, e.Departamento }, "destinos_nombre_departamento_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasComment("Indica si el lugar está habilitado para el catálogo de viajes.")
                .HasColumnName("activo");
            entity.Property(e => e.Departamento)
                .HasComment("Departamento de Honduras en el que se ubica el lugar.")
                .HasColumnName("departamento");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre del lugar o localidad.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.DestinoUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("destinos_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.DestinoUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("destinos_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<DisponibilidadHotel>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("disponibilidad_hotel_pkey");

            entity.ToTable("disponibilidad_hotel", "personal_odyssey_catalogo", tb => tb.HasComment("Inventario de habitaciones asignado a la agencia por hotel y noche."));

            entity.HasIndex(e => new { e.HotelId, e.Noche }, "disponibilidad_hotel_hotel_id_noche_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Cerrado)
                .HasComment("Indica si la agencia dejó de aceptar nuevos apartados para esa noche.")
                .HasColumnName("cerrado");
            entity.Property(e => e.CupoAgencia)
                .HasComment("Cantidad total de habitaciones asignadas a la agencia para esa noche.")
                .HasColumnName("cupo_agencia");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.HabitacionesOcupadas)
                .HasComment("Habitaciones apartadas o comprometidas dentro del cupo de la agencia.")
                .HasColumnName("habitaciones_ocupadas");
            entity.Property(e => e.HotelId)
                .HasComment("Hotel al que corresponde la disponibilidad.")
                .HasColumnName("hotel_id");
            entity.Property(e => e.Noche)
                .HasComment("Fecha local que identifica la noche de hospedaje. Se registra a las 00:00.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("noche");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Hotel).WithMany(p => p.DisponibilidadHotels)
                .HasForeignKey(d => d.HotelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("disponibilidad_hotel_hotel_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.DisponibilidadHotelUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("disponibilidad_hotel_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.DisponibilidadHotelUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("disponibilidad_hotel_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Empleado>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("empleados_pkey");

            entity.ToTable("empleados", "personal_odyssey_cuentas", tb => tb.HasComment("Perfiles del personal que opera la aplicación de la agencia."));

            entity.HasIndex(e => e.UsuarioId, "empleados_usuario_id_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre completo del empleado.")
                .HasColumnName("nombre");
            entity.Property(e => e.RolId)
                .HasComment("Rol que se asignó al empleado dentro de la aplicación.")
                .HasColumnName("rol_id");
            entity.Property(e => e.Telefono)
                .HasComment("Número de contacto del empleado, si está registrado.")
                .HasColumnName("telefono");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioId)
                .HasComment("Cuenta de acceso vinculada al perfil del empleado.")
                .HasColumnName("usuario_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Rol).WithMany(p => p.Empleados)
                .HasForeignKey(d => d.RolId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("empleados_rol_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.EmpleadoUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("empleados_usuario_creacion_id_fkey");

            entity.HasOne(d => d.Usuario).WithOne(p => p.EmpleadoUsuario)
                .HasForeignKey<Empleado>(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("empleados_usuario_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.EmpleadoUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("empleados_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<EstadosPago>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("estados_pago_pkey");

            entity.ToTable("estados_pago", "personal_odyssey_reservas", tb => tb.HasComment("Estados del ciclo de un pago simulado."));

            entity.HasIndex(e => e.Codigo, "estados_pago_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "estados_pago_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.EstadosPagoUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("estados_pago_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.EstadosPagoUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("estados_pago_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<EstadosReserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("estados_reserva_pkey");

            entity.ToTable("estados_reserva", "personal_odyssey_reservas", tb => tb.HasComment("Estados del ciclo de una reserva de viaje."));

            entity.HasIndex(e => e.Codigo, "estados_reserva_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "estados_reserva_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.EstadosReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("estados_reserva_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.EstadosReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("estados_reserva_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<EstadosSalidaTransporte>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("estados_salida_transporte_pkey");

            entity.ToTable("estados_salida_transporte", "personal_odyssey_catalogo", tb => tb.HasComment("Estados operativos de una salida de transporte."));

            entity.HasIndex(e => e.Codigo, "estados_salida_transporte_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "estados_salida_transporte_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.EstadosSalidaTransporteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("estados_salida_transporte_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.EstadosSalidaTransporteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("estados_salida_transporte_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<EventosReserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("eventos_reserva_pkey");

            entity.ToTable("eventos_reserva", "personal_odyssey_reservas", tb => tb.HasComment("Historial de decisiones, cambios y contingencias de cada reserva."));

            entity.HasIndex(e => new { e.ReservaId, e.FechaCreacion, e.Id }, "eventos_historial");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.AccionTomada)
                .HasComment("Descripción de la solución, decisión o acción tomada a raíz del evento.")
                .HasColumnName("accion_tomada");
            entity.Property(e => e.AutorUsuarioId)
                .HasComment("Cuenta de la persona que originó el evento. Vacía para eventos del sistema.")
                .HasColumnName("autor_usuario_id");
            entity.Property(e => e.Detalle)
                .HasDefaultValueSql("'{}'::jsonb")
                .HasComment("Datos adicionales en JSON, por ejemplo el itinerario anterior y el actualizado.")
                .HasColumnType("jsonb")
                .HasColumnName("detalle");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Motivo)
                .HasComment("Razón registrada para el evento, por ejemplo el motivo de la cancelación.")
                .HasColumnName("motivo");
            entity.Property(e => e.OrigenEventoReservaId)
                .HasComment("Indica si el evento se originó en el cliente, un empleado o el sistema.")
                .HasColumnName("origen_evento_reserva_id");
            entity.Property(e => e.ReservaId)
                .HasComment("Reserva a la que corresponde el evento.")
                .HasColumnName("reserva_id");
            entity.Property(e => e.TipoEventoReservaId)
                .HasComment("Tipo de acontecimiento registrado en el historial.")
                .HasColumnName("tipo_evento_reserva_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.AutorUsuario).WithMany(p => p.EventosReservaAutorUsuarios)
                .HasForeignKey(d => d.AutorUsuarioId)
                .HasConstraintName("eventos_reserva_autor_usuario_id_fkey");

            entity.HasOne(d => d.OrigenEventoReserva).WithMany(p => p.EventosReservas)
                .HasForeignKey(d => d.OrigenEventoReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("eventos_reserva_origen_evento_reserva_id_fkey");

            entity.HasOne(d => d.Reserva).WithMany(p => p.EventosReservas)
                .HasForeignKey(d => d.ReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("eventos_reserva_reserva_id_fkey");

            entity.HasOne(d => d.TipoEventoReserva).WithMany(p => p.EventosReservas)
                .HasForeignKey(d => d.TipoEventoReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("eventos_reserva_tipo_evento_reserva_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.EventosReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("eventos_reserva_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.EventosReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("eventos_reserva_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Hotele>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("hoteles_pkey");

            entity.ToTable("hoteles", "personal_odyssey_catalogo", tb => tb.HasComment("Hoteles con los que puede trabajar la agencia."));

            entity.HasIndex(e => new { e.DestinoId, e.Nombre }, "hoteles_destino_id_nombre_key").IsUnique();

            entity.HasIndex(e => e.DestinoId, "hoteles_por_destino");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasComment("Indica si el hotel está habilitado en el catálogo.")
                .HasColumnName("activo");
            entity.Property(e => e.Contacto)
                .HasComment("Información de contacto para coordinar con el hotel.")
                .HasColumnName("contacto");
            entity.Property(e => e.DestinoId)
                .HasComment("Lugar en el que se encuentra el hotel.")
                .HasColumnName("destino_id");
            entity.Property(e => e.Direccion)
                .HasComment("Dirección física o referencia de ubicación del hotel.")
                .HasColumnName("direccion");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre comercial del hotel.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Destino).WithMany(p => p.Hoteles)
                .HasForeignKey(d => d.DestinoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("hoteles_destino_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.HoteleUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("hoteles_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.HoteleUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("hoteles_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<ImagenesPaquete>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("imagenes_paquete_pkey");

            entity.ToTable("imagenes_paquete", "personal_odyssey_catalogo", tb => tb.HasComment("Imágenes que el cliente puede recorrer en el carrusel de un paquete."));

            entity.HasIndex(e => new { e.PaqueteId, e.Orden }, "imagenes_paquete_paquete_id_orden_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Orden)
                .HasComment("Posición de la imagen dentro del carrusel.")
                .HasColumnName("orden");
            entity.Property(e => e.PaqueteId)
                .HasComment("Paquete al que pertenece la imagen.")
                .HasColumnName("paquete_id");
            entity.Property(e => e.ReferenciaArchivo)
                .HasComment("URL o clave del archivo en el servicio de almacenamiento.")
                .HasColumnName("referencia_archivo");
            entity.Property(e => e.TextoAlternativo)
                .HasComment("Texto que describe la imagen para lectores de pantalla.")
                .HasColumnName("texto_alternativo");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Paquete).WithMany(p => p.ImagenesPaquetes)
                .HasForeignKey(d => d.PaqueteId)
                .HasConstraintName("imagenes_paquete_paquete_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ImagenesPaqueteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("imagenes_paquete_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ImagenesPaqueteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("imagenes_paquete_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Impuesto>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("impuestos_pkey");

            entity.ToTable("impuestos", "personal_odyssey_reservas", tb => tb.HasComment("Catálogo de impuestos y tasas que la aplicación puede aplicar a los servicios de una reserva."));

            entity.HasIndex(e => e.Codigo, "impuestos_codigo_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del impuesto o tasa, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código estable que usa la aplicación para identificar la regla de cálculo.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre del impuesto o tasa, con la modalidad correspondiente si la hay.")
                .HasColumnName("nombre");
            entity.Property(e => e.TasaPorcentaje)
                .HasPrecision(7, 4)
                .HasComment("Porcentaje de referencia actual. Un valor de 15 representa el quince por ciento.")
                .HasColumnName("tasa_porcentaje");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ImpuestoUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("impuestos_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ImpuestoUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("impuestos_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<ImpuestosReserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("impuestos_reserva_pkey");

            entity.ToTable("impuestos_reserva", "personal_odyssey_reservas", tb => tb.HasComment("Desglose de impuestos de una reserva por concepto, con la base, tasa e importe que se aplicaron."));

            entity.HasIndex(e => e.ReservaId, "impuestos_reserva_por_reserva").HasFilter("(NOT eliminado)");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del renglón fiscal, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.BaseImponible)
                .HasPrecision(18, 2)
                .HasComment("Importe del servicio sobre el que se calculó el tributo, en la moneda de la reserva.")
                .HasColumnName("base_imponible");
            entity.Property(e => e.Concepto)
                .HasComment("Descripción del servicio que da origen al cargo, por ejemplo el alojamiento.")
                .HasColumnName("concepto");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Importe)
                .HasPrecision(18, 2)
                .HasComment("Monto del tributo calculado antes de exoneraciones, en la moneda de la reserva.")
                .HasColumnName("importe");
            entity.Property(e => e.ImporteExonerado)
                .HasPrecision(18, 2)
                .HasComment("Parte del tributo que se deja de cobrar, en la moneda de la reserva. C# la registra tras verificar el respaldo aplicable.")
                .HasColumnName("importe_exonerado");
            entity.Property(e => e.ImpuestoId)
                .HasComment("Impuesto o tasa de origen según el catálogo.")
                .HasColumnName("impuesto_id");
            entity.Property(e => e.IncluidoEnSubtotal)
                .HasComment("Indica que el tributo después de la exoneración ya forma parte del precio de los servicios.")
                .HasColumnName("incluido_en_subtotal");
            entity.Property(e => e.NumeroOrdenCompraExenta)
                .HasComment("Número de la Orden de Compra Exenta (OCE) que ampara el cargo, cuando corresponda.")
                .HasColumnName("numero_orden_compra_exenta");
            entity.Property(e => e.NumeroResolucionExoneracion)
                .HasComment("Número de la resolución de exoneración emitida por SEFIN, cuando corresponda.")
                .HasColumnName("numero_resolucion_exoneracion");
            entity.Property(e => e.ReservaId)
                .HasComment("Reserva a la que corresponde el cargo o impuesto incluido.")
                .HasColumnName("reserva_id");
            entity.Property(e => e.TasaPorcentaje)
                .HasPrecision(7, 4)
                .HasComment("Porcentaje aplicado a este renglón. Conserva su valor si cambia el catálogo.")
                .HasColumnName("tasa_porcentaje");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Impuesto).WithMany(p => p.ImpuestosReservas)
                .HasForeignKey(d => d.ImpuestoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("impuestos_reserva_impuesto_id_fkey");

            entity.HasOne(d => d.Reserva).WithMany(p => p.ImpuestosReservas)
                .HasForeignKey(d => d.ReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("impuestos_reserva_reserva_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ImpuestosReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("impuestos_reserva_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ImpuestosReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("impuestos_reserva_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<MediosTransporte>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("medios_transporte_pkey");

            entity.ToTable("medios_transporte", "personal_odyssey_catalogo", tb => tb.HasComment("Medios disponibles para los servicios de transporte."));

            entity.HasIndex(e => e.Codigo, "medios_transporte_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "medios_transporte_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.MediosTransporteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("medios_transporte_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.MediosTransporteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("medios_transporte_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<ModalidadesReserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("modalidades_reserva_pkey");

            entity.ToTable("modalidades_reserva", "personal_odyssey_reservas", tb => tb.HasComment("Formas en que el cliente arma una reserva."));

            entity.HasIndex(e => e.Codigo, "modalidades_reserva_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "modalidades_reserva_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ModalidadesReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("modalidades_reserva_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ModalidadesReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("modalidades_reserva_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Moneda>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("monedas_pkey");

            entity.ToTable("monedas", "personal_odyssey_reservas", tb => tb.HasComment("Monedas habilitadas para registrar precios de reserva."));

            entity.HasIndex(e => e.Codigo, "monedas_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "monedas_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.MonedaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("monedas_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.MonedaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("monedas_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Notificacione>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("notificaciones_pkey");

            entity.ToTable("notificaciones", "personal_odyssey_reservas", tb => tb.HasComment("Avisos que aparecen en la campana del cliente."));

            entity.HasIndex(e => new { e.ClienteId, e.EnviadaEn }, "notificaciones_historial").IsDescending(false, true);

            entity.HasIndex(e => e.ClienteId, "notificaciones_no_leidas").HasFilter("((leida_en IS NULL) AND (NOT eliminado))");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.ClienteId)
                .HasComment("Cliente destinatario de la notificación.")
                .HasColumnName("cliente_id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.EnviadaEn)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora en que el aviso quedó disponible para el cliente.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("enviada_en");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.LeidaEn)
                .HasComment("Fecha y hora de lectura. Vacía mientras el aviso siga sin leer.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("leida_en");
            entity.Property(e => e.Mensaje)
                .HasComment("Texto que se muestra al cliente.")
                .HasColumnName("mensaje");
            entity.Property(e => e.ReservaId)
                .HasComment("Reserva que se abre al consultar el aviso.")
                .HasColumnName("reserva_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.NotificacioneUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("notificaciones_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.NotificacioneUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("notificaciones_usuario_modificacion_id_fkey");

            entity.HasOne(d => d.Reserva).WithMany(p => p.Notificaciones)
                .HasPrincipalKey(p => new { p.Id, p.ClienteId })
                .HasForeignKey(d => new { d.ReservaId, d.ClienteId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("notificaciones_reserva_id_cliente_id_fkey");
        });

        modelBuilder.Entity<Oferta>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("ofertas_pkey");

            entity.ToTable("ofertas", "personal_odyssey_catalogo", tb => tb.HasComment("Promociones con vigencia para un paquete o una salida específica."));

            entity.HasIndex(e => e.PaqueteId, "ofertas_por_paquete").HasFilter("activa");

            entity.HasIndex(e => e.SalidaPaqueteId, "ofertas_por_salida").HasFilter("activa");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activa)
                .HasDefaultValue(true)
                .HasComment("Indica si la agencia habilitó la promoción.")
                .HasColumnName("activa");
            entity.Property(e => e.DescuentoPersona)
                .HasPrecision(12, 2)
                .HasComment("Importe en lempiras que se descuenta por viajero.")
                .HasColumnName("descuento_persona");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.MinimoViajeros)
                .HasDefaultValue(1)
                .HasComment("Cantidad mínima de viajeros de la misma reserva para aplicar la promoción.")
                .HasColumnName("minimo_viajeros");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre comercial de la promoción.")
                .HasColumnName("nombre");
            entity.Property(e => e.PaqueteId)
                .HasComment("Paquete al que aplica una promoción general.")
                .HasColumnName("paquete_id");
            entity.Property(e => e.SalidaPaqueteId)
                .HasComment("Salida a la que aplica una promoción específica.")
                .HasColumnName("salida_paquete_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");
            entity.Property(e => e.VigenteDesde)
                .HasComment("Fecha y hora de inicio de la promoción.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("vigente_desde");
            entity.Property(e => e.VigenteHasta)
                .HasComment("Fecha y hora de fin de la promoción.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("vigente_hasta");

            entity.HasOne(d => d.Paquete).WithMany(p => p.Oferta)
                .HasForeignKey(d => d.PaqueteId)
                .HasConstraintName("ofertas_paquete_id_fkey");

            entity.HasOne(d => d.SalidaPaquete).WithMany(p => p.Oferta)
                .HasForeignKey(d => d.SalidaPaqueteId)
                .HasConstraintName("ofertas_salida_paquete_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.OfertaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("ofertas_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.OfertaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("ofertas_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<OpcionesPaquete>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("opciones_paquete_pkey");

            entity.ToTable("opciones_paquete", "personal_odyssey_catalogo", tb => tb.HasComment("Cambios que se pueden ofrecer sobre los servicios base de una salida."));

            entity.HasIndex(e => new { e.SalidaPaqueteId, e.NochesAdicionales }, "opciones_noches_unicas")
                .IsUnique()
                .HasFilter("(noches_adicionales IS NOT NULL)");

            entity.HasIndex(e => new { e.SalidaPaqueteId, e.PlanHotelId }, "opciones_plan_unico")
                .IsUnique()
                .HasFilter("(plan_hotel_id IS NOT NULL)");

            entity.HasIndex(e => new { e.SalidaPaqueteId, e.TipoOpcionPaqueteId, e.SalidaTransporteId }, "opciones_transporte_unico")
                .IsUnique()
                .HasFilter("(salida_transporte_id IS NOT NULL)");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activa)
                .HasDefaultValue(true)
                .HasComment("Indica si la opción está habilitada para seleccionarse.")
                .HasColumnName("activa");
            entity.Property(e => e.AjustePersona)
                .HasPrecision(12, 2)
                .HasComment("Ajuste en lempiras por viajero al seleccionar la opción. Puede aumentar o reducir el precio.")
                .HasColumnName("ajuste_persona");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.NochesAdicionales)
                .HasComment("Cantidad de noches que agrega una opción de extensión.")
                .HasColumnName("noches_adicionales");
            entity.Property(e => e.PlanHotelId)
                .HasComment("Plan alternativo cuando la opción cambia el hospedaje o la alimentación.")
                .HasColumnName("plan_hotel_id");
            entity.Property(e => e.SalidaPaqueteId)
                .HasComment("Salida del paquete a la que aplica la opción.")
                .HasColumnName("salida_paquete_id");
            entity.Property(e => e.SalidaTransporteId)
                .HasComment("Viaje alternativo cuando la opción cambia el transporte de ida o de vuelta.")
                .HasColumnName("salida_transporte_id");
            entity.Property(e => e.TipoOpcionPaqueteId)
                .HasComment("Tipo de cambio que representa esta opción.")
                .HasColumnName("tipo_opcion_paquete_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.PlanHotel).WithMany(p => p.OpcionesPaquetes)
                .HasForeignKey(d => d.PlanHotelId)
                .HasConstraintName("opciones_paquete_plan_hotel_id_fkey");

            entity.HasOne(d => d.SalidaPaquete).WithMany(p => p.OpcionesPaquetes)
                .HasForeignKey(d => d.SalidaPaqueteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("opciones_paquete_salida_paquete_id_fkey");

            entity.HasOne(d => d.SalidaTransporte).WithMany(p => p.OpcionesPaquetes)
                .HasForeignKey(d => d.SalidaTransporteId)
                .HasConstraintName("opciones_paquete_salida_transporte_id_fkey");

            entity.HasOne(d => d.TipoOpcionPaquete).WithMany(p => p.OpcionesPaquetes)
                .HasForeignKey(d => d.TipoOpcionPaqueteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("opciones_paquete_tipo_opcion_paquete_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.OpcionesPaqueteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("opciones_paquete_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.OpcionesPaqueteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("opciones_paquete_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<OrigenesEventoReserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("origenes_evento_reserva_pkey");

            entity.ToTable("origenes_evento_reserva", "personal_odyssey_reservas", tb => tb.HasComment("Orígenes admitidos para los eventos del historial de reservas."));

            entity.HasIndex(e => e.Codigo, "origenes_evento_reserva_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "origenes_evento_reserva_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.OrigenesEventoReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("origenes_evento_reserva_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.OrigenesEventoReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("origenes_evento_reserva_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Pago>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("pagos_pkey");

            entity.ToTable("pagos", "personal_odyssey_reservas", tb => tb.HasComment("Intentos, autorizaciones, cobros y reembolsos simulados de las reservas."));

            entity.HasIndex(e => e.ReservaId, "pagos_por_reserva");

            entity.HasIndex(e => e.ReferenciaSimulada, "pagos_referencia_simulada_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.EstadoPagoId)
                .HasComment("Estado actual del intento de pago simulado.")
                .HasColumnName("estado_pago_id");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Monto)
                .HasPrecision(18, 2)
                .HasComment("Importe del intento de pago, en la moneda de la reserva.")
                .HasColumnName("monto");
            entity.Property(e => e.MontoReembolsado)
                .HasPrecision(18, 2)
                .HasComment("Importe acumulado devuelto para este pago simulado.")
                .HasColumnName("monto_reembolsado");
            entity.Property(e => e.ReferenciaSimulada)
                .HasComment("Referencia única asignada por el simulador al intento de pago, si existe.")
                .HasColumnName("referencia_simulada");
            entity.Property(e => e.ReservaId)
                .HasComment("Reserva a la que corresponde el intento de pago.")
                .HasColumnName("reserva_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.EstadoPago).WithMany(p => p.Pagos)
                .HasForeignKey(d => d.EstadoPagoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pagos_estado_pago_id_fkey");

            entity.HasOne(d => d.Reserva).WithMany(p => p.Pagos)
                .HasForeignKey(d => d.ReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("pagos_reserva_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.PagoUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("pagos_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.PagoUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("pagos_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Paquete>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("paquetes_pkey");

            entity.ToTable("paquetes", "personal_odyssey_catalogo", tb => tb.HasComment("Plantillas de viajes que la agencia puede publicar para distintas fechas."));

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Descripcion)
                .HasComment("Resumen de la experiencia y lo que suele incluir el paquete.")
                .HasColumnName("descripcion");
            entity.Property(e => e.DestinoId)
                .HasComment("Destino principal del paquete.")
                .HasColumnName("destino_id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.NochesBase)
                .HasComment("Cantidad de noches prevista en el paquete base.")
                .HasColumnName("noches_base");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre comercial visible en el catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.Personalizable)
                .HasComment("Indica si el paquete permite cambios.")
                .HasColumnName("personalizable");
            entity.Property(e => e.Publicado)
                .HasComment("Indica si el paquete puede mostrarse en el catálogo del cliente.")
                .HasColumnName("publicado");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Destino).WithMany(p => p.Paquetes)
                .HasForeignKey(d => d.DestinoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("paquetes_destino_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.PaqueteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("paquetes_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.PaqueteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("paquetes_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<PlanesHotel>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("planes_hotel_pkey");

            entity.ToTable("planes_hotel", "personal_odyssey_catalogo", tb => tb.HasComment("Planes de hospedaje y alimentación que ofrece cada hotel."));

            entity.HasIndex(e => new { e.Id, e.HotelId }, "planes_hotel_id_hotel_id_key").IsUnique();

            entity.HasIndex(e => e.HotelId, "planes_por_hotel");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasComment("Indica si el plan puede ofrecerse a los clientes.")
                .HasColumnName("activo");
            entity.Property(e => e.Descripcion)
                .HasComment("Detalle de lo que incluye el plan de hospedaje.")
                .HasColumnName("descripcion");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.HotelId)
                .HasComment("Hotel que ofrece el plan.")
                .HasColumnName("hotel_id");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre del plan de hospedaje.")
                .HasColumnName("nombre");
            entity.Property(e => e.TarifaNoche)
                .HasPrecision(12, 2)
                .HasComment("Tarifa en lempiras por habitación y noche para este plan.")
                .HasColumnName("tarifa_noche");
            entity.Property(e => e.TipoAlimentacionId)
                .HasComment("Tipo de alimentación incluida en el plan.")
                .HasColumnName("tipo_alimentacion_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");
            entity.Property(e => e.VigenteDesde)
                .HasComment("Fecha de inicio de vigencia del plan.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("vigente_desde");
            entity.Property(e => e.VigenteHasta)
                .HasComment("Última fecha de vigencia, si tiene un fin definido.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("vigente_hasta");

            entity.HasOne(d => d.Hotel).WithMany(p => p.PlanesHotels)
                .HasForeignKey(d => d.HotelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("planes_hotel_hotel_id_fkey");

            entity.HasOne(d => d.TipoAlimentacion).WithMany(p => p.PlanesHotels)
                .HasForeignKey(d => d.TipoAlimentacionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("planes_hotel_tipo_alimentacion_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.PlanesHotelUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("planes_hotel_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.PlanesHotelUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("planes_hotel_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Reserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("reservas_pkey");

            entity.ToTable("reservas", "personal_odyssey_reservas", tb => tb.HasComment("Solicitudes de viaje con sus servicios elegidos, precios y datos de aprobación."));

            entity.HasIndex(e => new { e.ClienteId, e.FechaCreacion }, "reservas_historial").IsDescending(false, true);

            entity.HasIndex(e => new { e.Id, e.ClienteId }, "reservas_id_cliente_id_key").IsUnique();

            entity.HasIndex(e => new { e.EstadoReservaId, e.VenceEn }, "reservas_por_estado_y_vencimiento").HasFilter("(NOT eliminado)");

            entity.HasIndex(e => new { e.HotelId, e.Entrada, e.Salida }, "reservas_por_hotel");

            entity.HasIndex(e => e.TransporteIdaId, "reservas_por_transporte_ida");

            entity.HasIndex(e => e.TransporteVueltaId, "reservas_por_transporte_vuelta");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.AgenteId)
                .HasComment("Empleado que atendió o tomó la decisión sobre la solicitud.")
                .HasColumnName("agente_id");
            entity.Property(e => e.ClienteId)
                .HasComment("Cliente que solicitó la reserva.")
                .HasColumnName("cliente_id");
            entity.Property(e => e.DecididaEn)
                .HasComment("Fecha y hora en que se registró la decisión sobre la solicitud.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("decidida_en");
            entity.Property(e => e.DescuentoPersona)
                .HasPrecision(12, 2)
                .HasComment("Importe descontado a cada viajero en esta reserva.")
                .HasColumnName("descuento_persona");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.Entrada)
                .HasComment("Fecha de entrada al hotel.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("entrada");
            entity.Property(e => e.EstadoReservaId)
                .HasComment("Estado actual de la solicitud o del viaje.")
                .HasColumnName("estado_reserva_id");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Habitaciones)
                .HasComment("Cantidad de habitaciones solicitadas para la estancia.")
                .HasColumnName("habitaciones");
            entity.Property(e => e.HotelConfirmadoEn)
                .HasComment("Fecha y hora en que la agencia registró la confirmación del hotel.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("hotel_confirmado_en");
            entity.Property(e => e.HotelId)
                .HasComment("Hotel elegido para la estancia.")
                .HasColumnName("hotel_id");
            entity.Property(e => e.ModalidadReservaId)
                .HasComment("Modalidad con la que se seleccionaron los servicios del viaje.")
                .HasColumnName("modalidad_reserva_id");
            entity.Property(e => e.MonedaId)
                .HasComment("Moneda en la que se registraron los importes de la reserva.")
                .HasColumnName("moneda_id");
            entity.Property(e => e.OfertaId)
                .HasComment("Oferta aplicada al precio de la reserva, si corresponde.")
                .HasColumnName("oferta_id");
            entity.Property(e => e.PlanHotelId)
                .HasComment("Plan de hospedaje elegido en el hotel de la reserva.")
                .HasColumnName("plan_hotel_id");
            entity.Property(e => e.PrecioBrutoPersona)
                .HasPrecision(12, 2)
                .HasComment("Precio por viajero antes de aplicar la promoción.")
                .HasColumnName("precio_bruto_persona");
            entity.Property(e => e.PrecioFinalPersona)
                .HasPrecision(12, 2)
                .HasComputedColumnSql("(precio_bruto_persona - descuento_persona)", true)
                .HasComment("Precio por viajero calculado como precio bruto menos descuento.")
                .HasColumnName("precio_final_persona");
            entity.Property(e => e.RtnComprador)
                .HasComment("Registro Tributario Nacional de la persona o entidad a cuyo nombre se realiza la compra. Puede quedar vacío cuando no corresponde registrarlo.")
                .HasColumnName("rtn_comprador");
            entity.Property(e => e.Salida)
                .HasComment("Fecha de salida del hotel.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("salida");
            entity.Property(e => e.SalidaPaqueteId)
                .HasComment("Salida publicada que se usó como base. Vacía para viajes armados desde cero.")
                .HasColumnName("salida_paquete_id");
            entity.Property(e => e.TerminosAceptados)
                .HasComment("Copia del texto de los términos aceptados al solicitar la reserva.")
                .HasColumnName("terminos_aceptados");
            entity.Property(e => e.Total)
                .HasPrecision(18, 2)
                .HasComputedColumnSql("((precio_bruto_persona - descuento_persona) * (viajeros)::numeric)", true)
                .HasComment("Precio final por viajero multiplicado por la cantidad de viajeros, antes de agregar cargos fiscales separados. Para cobrar, consultar resumen_importes_reserva.total_a_pagar.")
                .HasColumnName("total");
            entity.Property(e => e.TransporteConfirmadoEn)
                .HasComment("Fecha y hora en que la agencia registró la confirmación del transporte.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("transporte_confirmado_en");
            entity.Property(e => e.TransporteIdaId)
                .HasComment("Salida elegida para el tramo de ida.")
                .HasColumnName("transporte_ida_id");
            entity.Property(e => e.TransporteVueltaId)
                .HasComment("Salida elegida para el tramo de regreso.")
                .HasColumnName("transporte_vuelta_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");
            entity.Property(e => e.VenceEn)
                .HasComment("Fecha y hora límite para que la agencia decida sobre la solicitud.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("vence_en");
            entity.Property(e => e.Viajeros)
                .HasComment("Cantidad de personas incluidas en la reserva.")
                .HasColumnName("viajeros");

            entity.HasOne(d => d.Agente).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.AgenteId)
                .HasConstraintName("reservas_agente_id_fkey");

            entity.HasOne(d => d.Cliente).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_cliente_id_fkey");

            entity.HasOne(d => d.EstadoReserva).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.EstadoReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_estado_reserva_id_fkey");

            entity.HasOne(d => d.Hotel).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.HotelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_hotel_id_fkey");

            entity.HasOne(d => d.ModalidadReserva).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.ModalidadReservaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_modalidad_reserva_id_fkey");

            entity.HasOne(d => d.Moneda).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_moneda_id_fkey");

            entity.HasOne(d => d.Oferta).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.OfertaId)
                .HasConstraintName("reservas_oferta_id_fkey");

            entity.HasOne(d => d.SalidaPaquete).WithMany(p => p.Reservas)
                .HasForeignKey(d => d.SalidaPaqueteId)
                .HasConstraintName("reservas_salida_paquete_id_fkey");

            entity.HasOne(d => d.TransporteIda).WithMany(p => p.ReservaTransporteIda)
                .HasForeignKey(d => d.TransporteIdaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_transporte_ida_id_fkey");

            entity.HasOne(d => d.TransporteVuelta).WithMany(p => p.ReservaTransporteVuelta)
                .HasForeignKey(d => d.TransporteVueltaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_transporte_vuelta_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("reservas_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("reservas_usuario_modificacion_id_fkey");

            entity.HasOne(d => d.PlanesHotel).WithMany(p => p.Reservas)
                .HasPrincipalKey(p => new { p.Id, p.HotelId })
                .HasForeignKey(d => new { d.PlanHotelId, d.HotelId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("reservas_plan_hotel_id_hotel_id_fkey");
        });

        modelBuilder.Entity<ResumenImportesReserva>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("resumen_importes_reserva", "personal_odyssey_reservas");

            entity.Property(e => e.ImpuestosPorSumar)
                .HasComment("Suma de los impuestos que se agregan al subtotal.")
                .HasColumnName("impuestos_por_sumar");
            entity.Property(e => e.ReservaId)
                .HasComment("Identificador de la reserva.")
                .HasColumnName("reserva_id");
            entity.Property(e => e.Subtotal)
                .HasPrecision(18, 2)
                .HasComment("Precio de los servicios después de descuentos y antes de sumar cargos fiscales separados.")
                .HasColumnName("subtotal");
            entity.Property(e => e.TotalAPagar)
                .HasComment("Importe de la reserva que se usa para conciliar el pago, en la moneda de la reserva.")
                .HasColumnName("total_a_pagar");
            entity.Property(e => e.TotalExonerado)
                .HasComment("Suma de los importes de tributo que se dejaron de cobrar por exoneración.")
                .HasColumnName("total_exonerado");
            entity.Property(e => e.TotalImpuestos)
                .HasComment("Suma de los tributos después de descontar las exoneraciones, incluidos los que ya forman parte del precio.")
                .HasColumnName("total_impuestos");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("roles_pkey");

            entity.ToTable("roles", "personal_odyssey_cuentas", tb => tb.HasComment("Roles que se pueden asignar al personal de la agencia."));

            entity.HasIndex(e => e.Codigo, "roles_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "roles_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.RoleUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("roles_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.RoleUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("roles_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<SalidasPaquete>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("salidas_paquete_pkey");

            entity.ToTable("salidas_paquete", "personal_odyssey_catalogo", tb => tb.HasComment("Fechas y servicios base asociados a un paquete concreto."));

            entity.HasIndex(e => e.Entrada, "salidas_paquete_catalogo").HasFilter("(publicada AND (NOT eliminado))");

            entity.HasIndex(e => new { e.PaqueteId, e.Entrada }, "salidas_paquete_por_paquete");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.Entrada)
                .HasComment("Fecha de entrada al hotel incluido.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("entrada");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.PaqueteId)
                .HasComment("Paquete del catálogo que se ofrece en estas fechas.")
                .HasColumnName("paquete_id");
            entity.Property(e => e.PlanHotelId)
                .HasComment("Plan de hotel incluido en el precio base.")
                .HasColumnName("plan_hotel_id");
            entity.Property(e => e.PrecioBasePersona)
                .HasPrecision(12, 2)
                .HasComment("Precio base en lempiras por viajero antes de cambios y descuentos.")
                .HasColumnName("precio_base_persona");
            entity.Property(e => e.Publicada)
                .HasComment("Indica si la salida está publicada para su consulta.")
                .HasColumnName("publicada");
            entity.Property(e => e.Salida)
                .HasComment("Fecha de salida del hotel incluido.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("salida");
            entity.Property(e => e.TransporteIdaId)
                .HasComment("Salida de transporte de ida incluida en el paquete base.")
                .HasColumnName("transporte_ida_id");
            entity.Property(e => e.TransporteVueltaId)
                .HasComment("Salida de transporte de vuelta incluida en el paquete base.")
                .HasColumnName("transporte_vuelta_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Paquete).WithMany(p => p.SalidasPaquetes)
                .HasForeignKey(d => d.PaqueteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("salidas_paquete_paquete_id_fkey");

            entity.HasOne(d => d.PlanHotel).WithMany(p => p.SalidasPaquetes)
                .HasForeignKey(d => d.PlanHotelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("salidas_paquete_plan_hotel_id_fkey");

            entity.HasOne(d => d.TransporteIda).WithMany(p => p.SalidasPaqueteTransporteIda)
                .HasForeignKey(d => d.TransporteIdaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("salidas_paquete_transporte_ida_id_fkey");

            entity.HasOne(d => d.TransporteVuelta).WithMany(p => p.SalidasPaqueteTransporteVuelta)
                .HasForeignKey(d => d.TransporteVueltaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("salidas_paquete_transporte_vuelta_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.SalidasPaqueteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("salidas_paquete_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.SalidasPaqueteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("salidas_paquete_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<SalidasTransporte>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("salidas_transporte_pkey");

            entity.ToTable("salidas_transporte", "personal_odyssey_catalogo", tb => tb.HasComment("Viajes programados de cada servicio de transporte y su inventario de asientos."));

            entity.HasIndex(e => new { e.ServicioId, e.SaleEn }, "salidas_transporte_servicio_id_sale_en_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.AsientosOcupados)
                .HasComment("Asientos apartados o comprometidos dentro del cupo de la agencia.")
                .HasColumnName("asientos_ocupados");
            entity.Property(e => e.CupoAgencia)
                .HasComment("Cantidad total de asientos asignados a la agencia para esa salida.")
                .HasColumnName("cupo_agencia");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.EstadoSalidaTransporteId)
                .HasComment("Estado operativo de la salida de transporte.")
                .HasColumnName("estado_salida_transporte_id");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.LlegaEn)
                .HasComment("Fecha y hora programadas de llegada.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("llega_en");
            entity.Property(e => e.SaleEn)
                .HasComment("Fecha y hora programadas de partida.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("sale_en");
            entity.Property(e => e.ServicioId)
                .HasComment("Servicio o ruta a la que pertenece la salida.")
                .HasColumnName("servicio_id");
            entity.Property(e => e.TarifaPersona)
                .HasPrecision(12, 2)
                .HasComment("Tarifa en lempiras por asiento.")
                .HasColumnName("tarifa_persona");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.EstadoSalidaTransporte).WithMany(p => p.SalidasTransportes)
                .HasForeignKey(d => d.EstadoSalidaTransporteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("salidas_transporte_estado_salida_transporte_id_fkey");

            entity.HasOne(d => d.Servicio).WithMany(p => p.SalidasTransportes)
                .HasForeignKey(d => d.ServicioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("salidas_transporte_servicio_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.SalidasTransporteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("salidas_transporte_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.SalidasTransporteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("salidas_transporte_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<ServiciosTransporte>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("servicios_transporte_pkey");

            entity.ToTable("servicios_transporte", "personal_odyssey_catalogo", tb => tb.HasComment("Rutas ofrecidas por los operadores de transporte de la agencia."));

            entity.HasIndex(e => new { e.OrigenId, e.DestinoId, e.MedioTransporteId }, "servicios_por_ruta");

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasComment("Indica si el servicio de transporte está habilitado en el catálogo.")
                .HasColumnName("activo");
            entity.Property(e => e.Contacto)
                .HasComment("Información para contactar al operador.")
                .HasColumnName("contacto");
            entity.Property(e => e.DestinoId)
                .HasComment("Lugar al que llega el servicio.")
                .HasColumnName("destino_id");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.MedioTransporteId)
                .HasComment("Medio utilizado por el servicio, por ejemplo marítimo.")
                .HasColumnName("medio_transporte_id");
            entity.Property(e => e.Operador)
                .HasComment("Nombre de la empresa o persona operadora del servicio.")
                .HasColumnName("operador");
            entity.Property(e => e.OrigenId)
                .HasComment("Lugar desde el que parte el servicio.")
                .HasColumnName("origen_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.Destino).WithMany(p => p.ServiciosTransporteDestinos)
                .HasForeignKey(d => d.DestinoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("servicios_transporte_destino_id_fkey");

            entity.HasOne(d => d.MedioTransporte).WithMany(p => p.ServiciosTransportes)
                .HasForeignKey(d => d.MedioTransporteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("servicios_transporte_medio_transporte_id_fkey");

            entity.HasOne(d => d.Origen).WithMany(p => p.ServiciosTransporteOrigens)
                .HasForeignKey(d => d.OrigenId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("servicios_transporte_origen_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.ServiciosTransporteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("servicios_transporte_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.ServiciosTransporteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("servicios_transporte_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<TiposAlimentacion>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("tipos_alimentacion_pkey");

            entity.ToTable("tipos_alimentacion", "personal_odyssey_catalogo", tb => tb.HasComment("Modalidades de alimentación que pueden ofrecer los hoteles."));

            entity.HasIndex(e => e.Codigo, "tipos_alimentacion_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "tipos_alimentacion_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.TiposAlimentacionUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("tipos_alimentacion_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.TiposAlimentacionUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("tipos_alimentacion_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<TiposEventoReserva>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("tipos_evento_reserva_pkey");

            entity.ToTable("tipos_evento_reserva", "personal_odyssey_reservas", tb => tb.HasComment("Clases de hechos que se anotan en el historial de una reserva."));

            entity.HasIndex(e => e.Codigo, "tipos_evento_reserva_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "tipos_evento_reserva_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.TiposEventoReservaUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("tipos_evento_reserva_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.TiposEventoReservaUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("tipos_evento_reserva_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<TiposOpcionPaquete>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("tipos_opcion_paquete_pkey");

            entity.ToTable("tipos_opcion_paquete", "personal_odyssey_catalogo", tb => tb.HasComment("Clases de personalización permitidas en una salida de paquete."));

            entity.HasIndex(e => e.Codigo, "tipos_opcion_paquete_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "tipos_opcion_paquete_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.TiposOpcionPaqueteUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("tipos_opcion_paquete_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.TiposOpcionPaqueteUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("tipos_opcion_paquete_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<TiposUsuario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("tipos_usuario_pkey");

            entity.ToTable("tipos_usuario", "personal_odyssey_cuentas", tb => tb.HasComment("Tipos de cuenta reconocidos por la aplicación."));

            entity.HasIndex(e => e.Codigo, "tipos_usuario_codigo_key").IsUnique();

            entity.HasIndex(e => e.Nombre, "tipos_usuario_nombre_key").IsUnique();

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Codigo)
                .HasComment("Código único y estable para identificar la opción desde la aplicación.")
                .HasColumnName("codigo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.Nombre)
                .HasComment("Nombre legible de la opción del catálogo.")
                .HasColumnName("nombre");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.TiposUsuarioUsuarioCreacions)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("tipos_usuario_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.TiposUsuarioUsuarioModificacions)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("tipos_usuario_usuario_modificacion_id_fkey");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("usuarios_pkey");

            entity.ToTable("usuarios", "personal_odyssey_cuentas", tb => tb.HasComment("Cuentas de acceso para clientes y empleados."));

            entity.Property(e => e.Id)
                .HasComment("Identificador interno del registro, generado por PostgreSQL.")
                .UseIdentityAlwaysColumn()
                .HasColumnName("id");
            entity.Property(e => e.Activo)
                .HasDefaultValue(true)
                .HasComment("Indica si la cuenta está habilitada para iniciar sesión.")
                .HasColumnName("activo");
            entity.Property(e => e.ContrasenaHash)
                .HasComment("Hash de la contraseña creado por el mecanismo de autenticación.")
                .HasColumnName("contrasena_hash");
            entity.Property(e => e.Correo)
                .HasComment("Correo utilizado para iniciar sesión. Su comparación de unicidad ignora mayúsculas.")
                .HasColumnName("correo");
            entity.Property(e => e.Eliminado)
                .HasComment("Indica si el registro está eliminado de forma lógica.")
                .HasColumnName("eliminado");
            entity.Property(e => e.FechaCreacion)
                .HasDefaultValueSql("(CURRENT_TIMESTAMP AT TIME ZONE 'America/Tegucigalpa'::text)")
                .HasComment("Fecha y hora local de Honduras en que PostgreSQL creó el registro.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_creacion");
            entity.Property(e => e.FechaModificacion)
                .HasComment("Fecha y hora local de Honduras del último cambio, registrada por PostgreSQL. Vacía hasta la primera edición.")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("fecha_modificacion");
            entity.Property(e => e.TipoUsuarioId)
                .HasComment("Tipo de cuenta asociado, tomado del catálogo de tipos de usuario.")
                .HasColumnName("tipo_usuario_id");
            entity.Property(e => e.UsuarioCreacionId)
                .HasComment("Cuenta que creó el registro. Puede quedar vacía en cargas iniciales y tareas automáticas.")
                .HasColumnName("usuario_creacion_id");
            entity.Property(e => e.UsuarioModificacionId)
                .HasComment("Cuenta que realizó el último cambio. Puede quedar vacía si no se ha editado o si el último cambio fue automático.")
                .HasColumnName("usuario_modificacion_id");

            entity.HasOne(d => d.TipoUsuario).WithMany(p => p.Usuarios)
                .HasForeignKey(d => d.TipoUsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("usuarios_tipo_usuario_id_fkey");

            entity.HasOne(d => d.UsuarioCreacion).WithMany(p => p.InverseUsuarioCreacion)
                .HasForeignKey(d => d.UsuarioCreacionId)
                .HasConstraintName("usuarios_usuario_creacion_id_fkey");

            entity.HasOne(d => d.UsuarioModificacion).WithMany(p => p.InverseUsuarioModificacion)
                .HasForeignKey(d => d.UsuarioModificacionId)
                .HasConstraintName("usuarios_usuario_modificacion_id_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
