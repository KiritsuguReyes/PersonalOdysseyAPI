using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.Controllers.Disponibilidad.Models;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;

namespace PersonalOdysseyAPI.Reglas;

/// <summary>
/// Resuelve una selección de viaje y calcula precio, descuento, impuestos y total.
/// Se usa al cotizar, al crear la reserva (bajo bloqueo) y al proponer o aceptar alternativas.
/// </summary>
public static class Cotizador
{
    public const string ConceptoAlojamiento = "Alojamiento";
    public const string ConceptoTransporte = "Transporte";

    /// <summary>
    /// Cotiza la selección. reservaActual (opcional) es una reserva que ya tiene cupos apartados:
    /// sus unidades cuentan como disponibles al verificar cupo.
    /// </summary>
    public static async Task<ResultadoCotizacion> CotizarAsync(
        PersonalOdysseyEntities db, SeleccionViajeModel seleccion, Reserva? reservaActual, bool verificarCupo, CancellationToken ct)
    {
        var ahora = HoraHonduras.Ahora();
        var modalidad = seleccion.Modalidad?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!ModalidadesCodigo.Todas.Contains(modalidad))
            return Falla(StatusCodes.Status422UnprocessableEntity, "MODALIDAD_INVALIDA", "La modalidad debe ser predeterminada, modificada o desde_cero");

        if (seleccion.Habitaciones > seleccion.Viajeros)
            return Falla(StatusCodes.Status422UnprocessableEntity, "HABITACIONES_INVALIDAS", "Las habitaciones no pueden superar a los viajeros");

        int planId, idaId, vueltaId;
        DateTime entrada, salida;
        decimal? precioPaquete = null;
        SalidasPaquete? salidaPaquete = null;
        var opcionIds = new List<int>();

        if (modalidad == ModalidadesCodigo.DesdeCero)
        {
            if (seleccion.SalidaPaqueteId is not null || seleccion.OpcionIds is { Count: > 0 })
                return Falla(StatusCodes.Status422UnprocessableEntity, "SELECCION_INVALIDA", "Un viaje desde cero no usa salida de paquete ni opciones");

            if (seleccion.HotelId is null || seleccion.PlanHotelId is null || seleccion.Entrada is null || seleccion.Salida is null
                || seleccion.TransporteIdaId is null || seleccion.TransporteVueltaId is null)
                return Falla(StatusCodes.Status422UnprocessableEntity, "SELECCION_INCOMPLETA",
                    "Indicá hotel, plan, entrada, salida y transporte de ida y vuelta");

            planId = seleccion.PlanHotelId.Value;
            idaId = seleccion.TransporteIdaId.Value;
            vueltaId = seleccion.TransporteVueltaId.Value;
            entrada = HoraHonduras.Normalizar(seleccion.Entrada.Value).Date;
            salida = HoraHonduras.Normalizar(seleccion.Salida.Value).Date;
        }
        else
        {
            if (seleccion.SalidaPaqueteId is null)
                return Falla(StatusCodes.Status422UnprocessableEntity, "SELECCION_INCOMPLETA", "Indicá la salida del paquete");

            salidaPaquete = await db.SalidasPaquetes.AsNoTracking()
                .Include(x => x.Paquete)
                .FirstOrDefaultAsync(x => x.Id == seleccion.SalidaPaqueteId && !x.Eliminado && x.Publicada
                    && x.Paquete.Publicado && !x.Paquete.Eliminado, ct);

            if (salidaPaquete is null)
                return Falla(StatusCodes.Status422UnprocessableEntity, "SALIDA_NO_PUBLICADA", "La salida del paquete no está publicada");

            planId = salidaPaquete.PlanHotelId;
            idaId = salidaPaquete.TransporteIdaId;
            vueltaId = salidaPaquete.TransporteVueltaId;
            entrada = salidaPaquete.Entrada.Date;
            salida = salidaPaquete.Salida.Date;
            precioPaquete = salidaPaquete.PrecioBasePersona;

            var pedidas = (seleccion.OpcionIds ?? []).Distinct().ToList();
            if (modalidad == ModalidadesCodigo.Predeterminada && pedidas.Count > 0)
                return Falla(StatusCodes.Status422UnprocessableEntity, "SELECCION_INVALIDA", "La modalidad predeterminada no admite opciones");

            if (modalidad == ModalidadesCodigo.Modificada)
            {
                if (!salidaPaquete.Paquete.Personalizable)
                    return Falla(StatusCodes.Status422UnprocessableEntity, "PAQUETE_NO_PERSONALIZABLE", "El paquete no permite cambios");

                if (pedidas.Count == 0)
                    return Falla(StatusCodes.Status422UnprocessableEntity, "SELECCION_INCOMPLETA", "Elegí al menos una opción para modificar el paquete");

                var opciones = await db.OpcionesPaquetes.AsNoTracking()
                    .Include(x => x.TipoOpcionPaquete)
                    .Where(x => pedidas.Contains(x.Id) && x.SalidaPaqueteId == salidaPaquete.Id && x.Activa && !x.Eliminado)
                    .ToListAsync(ct);

                if (opciones.Count != pedidas.Count)
                    return Falla(StatusCodes.Status422UnprocessableEntity, "OPCION_NO_PERMITIDA", "Una de las opciones no está disponible para esa salida");

                if (opciones.GroupBy(x => x.TipoOpcionPaqueteId).Any(g => g.Count() > 1))
                    return Falla(StatusCodes.Status422UnprocessableEntity, "OPCION_DUPLICADA", "Elegí como máximo una opción de cada tipo");

                foreach (var opcion in opciones)
                {
                    switch (opcion.TipoOpcionPaquete.Codigo)
                    {
                        case TiposOpcionCodigo.PlanHotel when opcion.PlanHotelId is not null:
                            planId = opcion.PlanHotelId.Value;
                            break;
                        case TiposOpcionCodigo.Ida when opcion.SalidaTransporteId is not null:
                            idaId = opcion.SalidaTransporteId.Value;
                            break;
                        case TiposOpcionCodigo.Vuelta when opcion.SalidaTransporteId is not null:
                            vueltaId = opcion.SalidaTransporteId.Value;
                            break;
                        case TiposOpcionCodigo.Noches when opcion.NochesAdicionales is not null:
                            salida = salida.AddDays(opcion.NochesAdicionales.Value);
                            break;
                        default:
                            return Falla(StatusCodes.Status422UnprocessableEntity, "OPCION_INCOMPLETA", "La opción no tiene el servicio que corresponde a su tipo");
                    }

                    precioPaquete += opcion.AjustePersona;
                }

                opcionIds = opciones.Select(x => x.Id).Order().ToList();
            }
        }

        if (salida <= entrada)
            return Falla(StatusCodes.Status422UnprocessableEntity, "FECHAS_INVALIDAS", "La salida del hotel debe ser posterior a la entrada");

        if (entrada < ahora.Date)
            return Falla(StatusCodes.Status422UnprocessableEntity, "FECHAS_INVALIDAS", "La fecha de entrada ya pasó");

        var noches = (salida - entrada).Days;

        var plan = await db.PlanesHotels.AsNoTracking()
            .Include(x => x.Hotel).ThenInclude(x => x.Destino)
            .Include(x => x.TipoAlimentacion)
            .FirstOrDefaultAsync(x => x.Id == planId && !x.Eliminado, ct);

        if (plan is null || !plan.Activo || !plan.Hotel.Activo || plan.Hotel.Eliminado)
            return Falla(StatusCodes.Status422UnprocessableEntity, "PLAN_NO_DISPONIBLE", "El plan de hotel no está disponible");

        if (modalidad == ModalidadesCodigo.DesdeCero && plan.HotelId != seleccion.HotelId)
            return Falla(StatusCodes.Status422UnprocessableEntity, "PLAN_NO_PERTENECE", "El plan no pertenece al hotel elegido");

        if (plan.VigenteDesde.Date > entrada || (plan.VigenteHasta is not null && plan.VigenteHasta.Value.Date < salida.AddDays(-1)))
            return Falla(StatusCodes.Status422UnprocessableEntity, "PLAN_NO_VIGENTE", "El plan no está vigente para todas las noches");

        var tramos = await db.SalidasTransportes.AsNoTracking()
            .Include(x => x.Servicio).ThenInclude(x => x.Origen)
            .Include(x => x.Servicio).ThenInclude(x => x.Destino)
            .Include(x => x.EstadoSalidaTransporte)
            .Where(x => (x.Id == idaId || x.Id == vueltaId) && !x.Eliminado)
            .ToListAsync(ct);

        var ida = tramos.FirstOrDefault(x => x.Id == idaId);
        var vuelta = tramos.FirstOrDefault(x => x.Id == vueltaId);
        if (ida is null || vuelta is null || idaId == vueltaId)
            return Falla(StatusCodes.Status422UnprocessableEntity, "TRANSPORTE_NO_EXISTE", "El transporte de ida o de vuelta no existe");

        var destinoHotel = plan.Hotel.DestinoId;
        var compatible = ida.Servicio.DestinoId == destinoHotel
                         && vuelta.Servicio.OrigenId == destinoHotel
                         && ida.Servicio.OrigenId == vuelta.Servicio.DestinoId
                         && (ida.SaleEn.Date == entrada || ida.LlegaEn.Date == entrada)
                         && vuelta.SaleEn.Date == salida;

        if (!compatible)
            return Falla(StatusCodes.Status422UnprocessableEntity, "TRANSPORTE_INCOMPATIBLE",
                "Los horarios de ida y vuelta no coinciden con el destino y las fechas del hotel");

        if (!ida.Servicio.Activo || !vuelta.Servicio.Activo || ida.Servicio.Eliminado || vuelta.Servicio.Eliminado)
            return Falla(StatusCodes.Status422UnprocessableEntity, "TRANSPORTE_NO_DISPONIBLE", "El servicio de transporte está inactivo");

        foreach (var tramo in new[] { ida, vuelta })
        {
            if (tramo.EstadoSalidaTransporte.Codigo != EstadosSalidaCodigo.Programada || tramo.SaleEn <= ahora)
                return Falla(StatusCodes.Status409Conflict, "TRANSPORTE_NO_DISPONIBLE", $"La salida de transporte {tramo.Id} no está disponible para la venta");
        }

        if (verificarCupo)
        {
            var errorCupo = await VerificarCupoAsync(db, plan.HotelId, entrada, salida, seleccion.Habitaciones,
                ida, vuelta, seleccion.Viajeros, reservaActual, ct);
            if (errorCupo is not null)
                return Falla(StatusCodes.Status409Conflict, "CUPO_INSUFICIENTE", errorCupo);
        }

        // Precio bruto por viajero
        var alojamientoReferencia = plan.TarifaNoche * noches * seleccion.Habitaciones;
        var transporteReferencia = (ida.TarifaPersona + vuelta.TarifaPersona) * seleccion.Viajeros;

        var precioBruto = precioPaquete
            ?? Redondear(alojamientoReferencia / seleccion.Viajeros + ida.TarifaPersona + vuelta.TarifaPersona);

        if (precioBruto <= 0)
            return Falla(StatusCodes.Status422UnprocessableEntity, "PRECIO_INVALIDO", "El precio calculado no es válido");

        // Promoción de grupo: entre las vigentes que cumplen el mínimo, se aplica la de mayor descuento por persona
        Oferta? oferta = null;
        if (salidaPaquete is not null)
        {
            oferta = await db.Ofertas.AsNoTracking()
                .Where(x => x.Activa && !x.Eliminado && x.VigenteDesde <= ahora && x.VigenteHasta >= ahora
                            && x.MinimoViajeros <= seleccion.Viajeros
                            && (x.SalidaPaqueteId == salidaPaquete.Id
                                || (x.SalidaPaqueteId == null && x.PaqueteId == salidaPaquete.PaqueteId)))
                .OrderByDescending(x => x.DescuentoPersona).ThenBy(x => x.Id)
                .FirstOrDefaultAsync(ct);
        }

        var descuento = oferta is null ? 0m : Math.Min(oferta.DescuentoPersona, precioBruto);
        var precioFinal = precioBruto - descuento;
        var subtotal = precioFinal * seleccion.Viajeros;

        var renglones = await CalcularImpuestosAsync(db, subtotal, alojamientoReferencia, transporteReferencia, ct);
        var impuestosPorSumar = renglones.Where(x => !x.IncluidoEnSubtotal).Sum(x => x.Importe);

        return new ResultadoCotizacion
        {
            Cotizacion = new CotizacionModel
            {
                Modalidad = modalidad,
                SalidaPaqueteId = salidaPaquete?.Id,
                PaqueteId = salidaPaquete?.PaqueteId,
                PaqueteNombre = salidaPaquete?.Paquete.Nombre,
                OpcionIds = opcionIds,
                HotelId = plan.HotelId,
                HotelNombre = plan.Hotel.Nombre,
                DestinoNombre = plan.Hotel.Destino.Nombre,
                PlanHotelId = plan.Id,
                PlanNombre = plan.Nombre,
                Alimentacion = plan.TipoAlimentacion.Nombre,
                Entrada = entrada,
                Salida = salida,
                Noches = noches,
                TransporteIda = MapearTramo(ida),
                TransporteVuelta = MapearTramo(vuelta),
                Viajeros = seleccion.Viajeros,
                Habitaciones = seleccion.Habitaciones,
                PrecioBrutoPersona = precioBruto,
                OfertaId = oferta?.Id,
                OfertaNombre = oferta?.Nombre,
                DescuentoPersona = descuento,
                PrecioFinalPersona = precioFinal,
                Subtotal = subtotal,
                Impuestos = renglones,
                ImpuestosPorSumar = impuestosPorSumar,
                TotalImpuestos = renglones.Sum(x => x.Importe),
                TotalAPagar = subtotal + impuestosPorSumar
            }
        };
    }

    /// <summary>
    /// Selección normalizada que se firma en el token y se compara en los reenvíos.
    /// </summary>
    public static SeleccionViajeModel Normalizar(CotizacionModel cotizacion) => new()
    {
        Modalidad = cotizacion.Modalidad,
        SalidaPaqueteId = cotizacion.SalidaPaqueteId,
        OpcionIds = cotizacion.OpcionIds.Count > 0 ? cotizacion.OpcionIds : null,
        HotelId = cotizacion.Modalidad == ModalidadesCodigo.DesdeCero ? cotizacion.HotelId : null,
        PlanHotelId = cotizacion.Modalidad == ModalidadesCodigo.DesdeCero ? cotizacion.PlanHotelId : null,
        Entrada = cotizacion.Modalidad == ModalidadesCodigo.DesdeCero ? cotizacion.Entrada : null,
        Salida = cotizacion.Modalidad == ModalidadesCodigo.DesdeCero ? cotizacion.Salida : null,
        TransporteIdaId = cotizacion.Modalidad == ModalidadesCodigo.DesdeCero ? cotizacion.TransporteIda.SalidaId : null,
        TransporteVueltaId = cotizacion.Modalidad == ModalidadesCodigo.DesdeCero ? cotizacion.TransporteVuelta.SalidaId : null,
        Viajeros = cotizacion.Viajeros,
        Habitaciones = cotizacion.Habitaciones
    };

    /// <summary>
    /// Devuelve null si hay cupo en todas las noches y en ambos tramos; si no, el motivo.
    /// </summary>
    public static async Task<string?> VerificarCupoAsync(
        PersonalOdysseyEntities db, int hotelId, DateTime entrada, DateTime salida, int habitaciones,
        SalidasTransporte ida, SalidasTransporte vuelta, int viajeros, Reserva? reservaActual, CancellationToken ct)
    {
        var noches = await db.DisponibilidadHotels.AsNoTracking()
            .Where(x => x.HotelId == hotelId && x.Noche >= entrada && x.Noche < salida && !x.Eliminado)
            .ToListAsync(ct);

        for (var noche = entrada; noche < salida; noche = noche.AddDays(1))
        {
            var fila = noches.FirstOrDefault(x => x.Noche.Date == noche);
            if (fila is null || fila.Cerrado)
                return $"El hotel no tiene cupo habilitado para la noche del {noche:yyyy-MM-dd}";

            var credito = reservaActual is not null && reservaActual.HotelId == hotelId
                          && noche >= reservaActual.Entrada.Date && noche < reservaActual.Salida.Date
                ? reservaActual.Habitaciones
                : 0;

            if (fila.CupoAgencia - fila.HabitacionesOcupadas + credito < habitaciones)
                return $"No quedan habitaciones suficientes para la noche del {noche:yyyy-MM-dd}";
        }

        foreach (var tramo in new[] { ida, vuelta })
        {
            var credito = reservaActual is not null
                          && (reservaActual.TransporteIdaId == tramo.Id || reservaActual.TransporteVueltaId == tramo.Id)
                ? reservaActual.Viajeros
                : 0;

            if (tramo.CupoAgencia - tramo.AsientosOcupados + credito < viajeros)
                return $"No quedan asientos suficientes en la salida de transporte {tramo.Id}";
        }

        return null;
    }

    /// <summary>
    /// Calcula los renglones fiscales por servicio. El subtotal se reparte entre alojamiento y transporte
    /// en proporción a sus tarifas de referencia. Las reglas por código están en ReglasImpuestos.
    /// </summary>
    public static async Task<List<RenglonImpuestoModel>> CalcularImpuestosAsync(
        PersonalOdysseyEntities db, decimal subtotal, decimal alojamientoReferencia, decimal transporteReferencia, CancellationToken ct)
    {
        var impuestos = await db.Impuestos.AsNoTracking().Where(x => !x.Eliminado).OrderBy(x => x.Id).ToListAsync(ct);

        var referencia = alojamientoReferencia + transporteReferencia;
        var baseAlojamiento = referencia <= 0 ? subtotal : Redondear(subtotal * alojamientoReferencia / referencia);
        var bases = new Dictionary<string, decimal>
        {
            [ConceptoAlojamiento] = baseAlojamiento,
            [ConceptoTransporte] = subtotal - baseAlojamiento
        };

        var renglones = new List<RenglonImpuestoModel>();
        foreach (var impuesto in impuestos)
        {
            if (!ReglasImpuestos.Reglas.TryGetValue(impuesto.Codigo, out var regla))
                continue;

            foreach (var concepto in regla.Conceptos)
            {
                var monto = bases[concepto];
                if (monto <= 0)
                    continue;

                decimal baseImponible, importe;
                if (regla.IncluidoEnTarifa)
                {
                    // El tributo ya viene dentro del precio: se separa la parte que le corresponde
                    baseImponible = Redondear(monto * 100m / (100m + impuesto.TasaPorcentaje));
                    importe = monto - baseImponible;
                }
                else
                {
                    baseImponible = monto;
                    importe = Redondear(monto * impuesto.TasaPorcentaje / 100m);
                }

                renglones.Add(new RenglonImpuestoModel
                {
                    ImpuestoId = impuesto.Id,
                    Codigo = impuesto.Codigo,
                    Nombre = impuesto.Nombre,
                    Concepto = concepto,
                    BaseImponible = baseImponible,
                    TasaPorcentaje = impuesto.TasaPorcentaje,
                    Importe = importe,
                    IncluidoEnSubtotal = regla.IncluidoEnTarifa
                });
            }
        }

        return renglones;
    }

    public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

    private static TramoCotizadoModel MapearTramo(SalidasTransporte tramo) => new()
    {
        SalidaId = tramo.Id,
        ServicioId = tramo.ServicioId,
        Operador = tramo.Servicio.Operador,
        Origen = tramo.Servicio.Origen.Nombre,
        Destino = tramo.Servicio.Destino.Nombre,
        SaleEn = tramo.SaleEn,
        LlegaEn = tramo.LlegaEn,
        TarifaPersona = tramo.TarifaPersona
    };

    private static ResultadoCotizacion Falla(int status, string codigo, string mensaje) =>
        new() { Status = status, ErrorCode = codigo, Mensaje = mensaje };
}

/// <summary>
/// Qué impuestos del catálogo se aplican a cada servicio. El catálogo personal_odyssey_reservas.impuestos
/// guarda la tasa; esta tabla decide el alcance. Un código que no aparece aquí no se aplica.
/// </summary>
public static class ReglasImpuestos
{
    public record Regla(string[] Conceptos, bool IncluidoEnTarifa);

    public static readonly Dictionary<string, Regla> Reglas = new()
    {
        // Impuesto sobre ventas al hospedaje, se suma al subtotal
        ["isv"] = new([Cotizador.ConceptoAlojamiento], false),
        // Tasa de turismo sobre el hospedaje, se suma al subtotal
        ["tasa_turismo"] = new([Cotizador.ConceptoAlojamiento], false),
        // ISV del transporte cuando la tarifa del operador ya lo incluye
        ["isv_transporte"] = new([Cotizador.ConceptoTransporte], true)
    };
}

public class ResultadoCotizacion
{
    public CotizacionModel? Cotizacion { get; init; }
    public int Status { get; init; } = StatusCodes.Status200OK;
    public string? ErrorCode { get; init; }
    public string? Mensaje { get; init; }
    public bool Exito => Cotizacion is not null;
}

public class CotizacionModel
{
    public string Modalidad { get; set; } = string.Empty;
    public int? SalidaPaqueteId { get; set; }
    public int? PaqueteId { get; set; }
    public string? PaqueteNombre { get; set; }
    public List<int> OpcionIds { get; set; } = [];
    public int HotelId { get; set; }
    public string HotelNombre { get; set; } = string.Empty;
    public string DestinoNombre { get; set; } = string.Empty;
    public int PlanHotelId { get; set; }
    public string PlanNombre { get; set; } = string.Empty;
    public string Alimentacion { get; set; } = string.Empty;
    public DateTime Entrada { get; set; }
    public DateTime Salida { get; set; }
    public int Noches { get; set; }
    public TramoCotizadoModel TransporteIda { get; set; } = new();
    public TramoCotizadoModel TransporteVuelta { get; set; } = new();
    public int Viajeros { get; set; }
    public int Habitaciones { get; set; }
    public decimal PrecioBrutoPersona { get; set; }
    public int? OfertaId { get; set; }
    public string? OfertaNombre { get; set; }
    public decimal DescuentoPersona { get; set; }
    public decimal PrecioFinalPersona { get; set; }
    public decimal Subtotal { get; set; }
    public List<RenglonImpuestoModel> Impuestos { get; set; } = [];
    public decimal ImpuestosPorSumar { get; set; }
    public decimal TotalImpuestos { get; set; }
    public decimal TotalAPagar { get; set; }
}

public class TramoCotizadoModel
{
    public int SalidaId { get; set; }
    public int ServicioId { get; set; }
    public string Operador { get; set; } = string.Empty;
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime SaleEn { get; set; }
    public DateTime LlegaEn { get; set; }
    public decimal TarifaPersona { get; set; }
}

public class RenglonImpuestoModel
{
    public int ImpuestoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Concepto { get; set; } = string.Empty;
    public decimal BaseImponible { get; set; }
    public decimal TasaPorcentaje { get; set; }
    public decimal Importe { get; set; }
    public bool IncluidoEnSubtotal { get; set; }
}
