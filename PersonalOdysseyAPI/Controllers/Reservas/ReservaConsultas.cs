using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Reservas.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Controllers.Reservas;

/// <summary>
/// Proyecciones de reserva que comparten la vista del cliente y la del personal.
/// </summary>
public static class ReservaConsultas
{
    public static IQueryable<ReservaResumenModel> Resumenes(PersonalOdysseyEntities db, IQueryable<Reserva> reservas) =>
        from r in reservas
        join i in db.ResumenImportesReservas on (int?)r.Id equals i.ReservaId into importes
        from i in importes.DefaultIfEmpty()
        select new ReservaResumenModel
        {
            ReservaId = r.Id,
            Estado = r.EstadoReserva.Codigo,
            EstadoNombre = r.EstadoReserva.Nombre,
            Modalidad = r.ModalidadReserva.Codigo,
            Paquete = r.SalidaPaquete != null ? r.SalidaPaquete.Paquete.Nombre : null,
            Destino = r.Hotel.Destino.Nombre,
            Hotel = r.Hotel.Nombre,
            Entrada = r.Entrada,
            Salida = r.Salida,
            Viajeros = r.Viajeros,
            PrecioFinalPersona = r.PrecioFinalPersona ?? 0,
            TotalAPagar = i != null ? i.TotalAPagar ?? 0 : 0,
            VenceEn = r.VenceEn,
            FechaSolicitud = r.FechaCreacion
        };

    public static async Task<ReservaDetalleModel?> DetalleAsync(PersonalOdysseyEntities db, IQueryable<Reserva> reservas, CancellationToken ct)
    {
        var detalle = await reservas.AsNoTracking()
            .Select(r => new ReservaDetalleModel
            {
                ReservaId = r.Id,
                Estado = r.EstadoReserva.Codigo,
                EstadoNombre = r.EstadoReserva.Nombre,
                Modalidad = r.ModalidadReserva.Codigo,
                SalidaPaqueteId = r.SalidaPaqueteId,
                Paquete = r.SalidaPaquete != null ? r.SalidaPaquete.Paquete.Nombre : null,
                Destino = r.Hotel.Destino.Nombre,
                HotelId = r.HotelId,
                Hotel = r.Hotel.Nombre,
                PlanHotelId = r.PlanHotelId,
                Plan = r.PlanesHotel.Nombre,
                Alimentacion = r.PlanesHotel.TipoAlimentacion.Nombre,
                Entrada = r.Entrada,
                Salida = r.Salida,
                Ida = new TramoReservaModel
                {
                    SalidaId = r.TransporteIdaId,
                    Operador = r.TransporteIda.Servicio.Operador,
                    Origen = r.TransporteIda.Servicio.Origen.Nombre,
                    Destino = r.TransporteIda.Servicio.Destino.Nombre,
                    SaleEn = r.TransporteIda.SaleEn,
                    LlegaEn = r.TransporteIda.LlegaEn,
                    Estado = r.TransporteIda.EstadoSalidaTransporte.Codigo
                },
                Vuelta = new TramoReservaModel
                {
                    SalidaId = r.TransporteVueltaId,
                    Operador = r.TransporteVuelta.Servicio.Operador,
                    Origen = r.TransporteVuelta.Servicio.Origen.Nombre,
                    Destino = r.TransporteVuelta.Servicio.Destino.Nombre,
                    SaleEn = r.TransporteVuelta.SaleEn,
                    LlegaEn = r.TransporteVuelta.LlegaEn,
                    Estado = r.TransporteVuelta.EstadoSalidaTransporte.Codigo
                },
                Viajeros = r.Viajeros,
                Habitaciones = r.Habitaciones,
                PrecioBrutoPersona = r.PrecioBrutoPersona,
                Oferta = r.Oferta != null ? r.Oferta.Nombre : null,
                DescuentoPersona = r.DescuentoPersona,
                PrecioFinalPersona = r.PrecioFinalPersona ?? 0,
                Moneda = r.Moneda.Codigo,
                VenceEn = r.VenceEn,
                HotelConfirmado = r.HotelConfirmadoEn != null,
                TransporteConfirmado = r.TransporteConfirmadoEn != null,
                DecididaEn = r.DecididaEn,
                FechaSolicitud = r.FechaCreacion,
                Impuestos = r.ImpuestosReservas.Where(x => !x.Eliminado).OrderBy(x => x.Id)
                    .Select(x => new ImpuestoReservaModel
                    {
                        ImpuestoReservaId = x.Id,
                        Impuesto = x.Impuesto.Nombre,
                        Concepto = x.Concepto,
                        BaseImponible = x.BaseImponible,
                        TasaPorcentaje = x.TasaPorcentaje,
                        Importe = x.Importe,
                        ImporteExonerado = x.ImporteExonerado,
                        IncluidoEnSubtotal = x.IncluidoEnSubtotal
                    }).ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (detalle is null)
            return null;

        detalle.Noches = (detalle.Salida.Date - detalle.Entrada.Date).Days;
        detalle.Importes = await ImportesAsync(db, detalle.ReservaId, ct);
        return detalle;
    }

    public static async Task<ImportesReservaModel> ImportesAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct) =>
        await db.ResumenImportesReservas.AsNoTracking()
            .Where(x => x.ReservaId == reservaId)
            .Select(x => new ImportesReservaModel
            {
                Subtotal = x.Subtotal ?? 0,
                TotalImpuestos = x.TotalImpuestos ?? 0,
                ImpuestosPorSumar = x.ImpuestosPorSumar ?? 0,
                TotalExonerado = x.TotalExonerado ?? 0,
                TotalAPagar = x.TotalAPagar ?? 0
            })
            .FirstOrDefaultAsync(ct) ?? new ImportesReservaModel();

    public static async Task<List<PagoReservaModel>> PagosAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct) =>
        await db.Pagos.AsNoTracking()
            .Where(x => x.ReservaId == reservaId && !x.Eliminado)
            .OrderBy(x => x.Id)
            .Select(x => new PagoReservaModel
            {
                PagoId = x.Id,
                Monto = x.Monto,
                MontoReembolsado = x.MontoReembolsado,
                Estado = x.EstadoPago.Codigo,
                EstadoNombre = x.EstadoPago.Nombre,
                Referencia = x.ReferenciaSimulada,
                Fecha = x.FechaCreacion,
                ActualizadoEn = x.FechaModificacion
            })
            .ToListAsync(ct);

    public static async Task<ReservaEstadoModel> EstadoAsync(
        PersonalOdysseyEntities db, int reservaId, string? resultadoPago, decimal reembolsado, CancellationToken ct)
    {
        var estado = await db.Reservas.AsNoTracking()
            .Where(x => x.Id == reservaId)
            .Select(x => new { x.EstadoReserva.Codigo, x.EstadoReserva.Nombre })
            .FirstAsync(ct);

        var importes = await ImportesAsync(db, reservaId, ct);

        return new ReservaEstadoModel
        {
            ReservaId = reservaId,
            Estado = estado.Codigo,
            EstadoNombre = estado.Nombre,
            TotalAPagar = importes.TotalAPagar,
            ResultadoPago = resultadoPago,
            MontoReembolsado = reembolsado
        };
    }

    /// <summary>
    /// Eventos visibles para el cliente, en orden cronológico, sin detalle interno.
    /// </summary>
    public static async Task<List<EventoPublicoModel>> EventosPublicosAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct)
    {
        var eventos = await db.EventosReservas.AsNoTracking()
            .Where(x => x.ReservaId == reservaId && !x.Eliminado)
            .OrderBy(x => x.FechaCreacion).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.FechaCreacion,
                Tipo = x.TipoEventoReserva.Codigo,
                TipoNombre = x.TipoEventoReserva.Nombre,
                x.Motivo,
                x.Detalle
            })
            .ToListAsync(ct);

        var resultado = new List<EventoPublicoModel>();
        foreach (var evento in eventos)
        {
            var (interno, mensaje) = ReservaReglas.LeerVisibilidad(evento.Detalle);
            if (interno)
                continue;

            var propuesta = evento.Tipo == TiposEventoCodigo.CambioItinerario ? DetallePropuesta.Leer(evento.Detalle) : null;

            resultado.Add(new EventoPublicoModel
            {
                EventoId = evento.Id,
                Fecha = evento.FechaCreacion,
                Tipo = evento.Tipo,
                TipoNombre = evento.TipoNombre,
                Mensaje = mensaje ?? evento.TipoNombre,
                Motivo = evento.Tipo is TiposEventoCodigo.Rechazo or TiposEventoCodigo.Cancelacion ? evento.Motivo : null,
                Propuesta = propuesta is null ? null : new PropuestaPublicaModel
                {
                    Estado = propuesta.EstadoPropuesta,
                    VenceEn = propuesta.VenceEn,
                    Itinerario = propuesta.Cotizacion,
                    ImporteAnterior = propuesta.ImporteAnterior,
                    ImporteNuevo = propuesta.ImporteNuevo,
                    Diferencia = propuesta.Diferencia
                }
            });
        }

        return resultado;
    }
}
