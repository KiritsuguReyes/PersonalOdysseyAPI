using Microsoft.EntityFrameworkCore;
using PersonalOdysseyAPI.DB.PersonalOdysseyEntities;
using PersonalOdysseyAPI.Reglas;

namespace PersonalOdysseyAPI.Background;

/// <summary>
/// Vence las reservas pendientes cuyo plazo terminó. Cada reserva se procesa en su propia transacción:
/// revalida estado y plazo bajo bloqueo, libera el cupo una sola vez, anula la autorización y deja evento y aviso.
/// </summary>
public class VencimientoReservasJob : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<VencimientoReservasJob> _logger;

    public VencimientoReservasJob(IServiceScopeFactory scopeFactory, ILogger<VencimientoReservasJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);

        do
        {
            try
            {
                var vencidas = await ProcesarAsync(stoppingToken);
                if (vencidas > 0)
                    _logger.LogInformation("Reservas vencidas: {Cantidad}", vencidas);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar el vencimiento de reservas");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<int> ProcesarAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PersonalOdysseyEntities>();

        var pendienteId = await db.IdCatalogoAsync<EstadosReserva>(EstadosReservaCodigo.Pendiente, ct);
        var ahora = HoraHonduras.Ahora();

        var ids = await db.Reservas.AsNoTracking()
            .Where(x => x.EstadoReservaId == pendienteId && x.VenceEn <= ahora && !x.Eliminado)
            .OrderBy(x => x.VenceEn)
            .Select(x => x.Id)
            .Take(100)
            .ToListAsync(ct);

        var vencidas = 0;
        foreach (var id in ids)
        {
            db.ChangeTracker.Clear();
            if (await VencerAsync(db, id, ct))
                vencidas++;
        }

        return vencidas;
    }

    private static async Task<bool> VencerAsync(PersonalOdysseyEntities db, int reservaId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var reserva = await ReservaReglas.BloquearReservaAsync(db, reservaId, ct);

            // Otra petición pudo decidir la reserva entre la consulta y el bloqueo
            if (reserva is null
                || !await ReservaReglas.TieneEstadoAsync(db, reserva, EstadosReservaCodigo.Pendiente, ct)
                || reserva.VenceEn > HoraHonduras.Ahora())
            {
                await transaction.RollbackAsync(ct);
                return false;
            }

            await ReservaReglas.LiberarCuposAsync(db, reserva, ct);
            var anuladas = await ReservaReglas.AnularAutorizacionesAsync(db, reserva.Id, ct);
            await ReservaReglas.CambiarEstadoAsync(db, reserva, EstadosReservaCodigo.Vencida, ct);
            reserva.DecididaEn = HoraHonduras.Ahora();

            await ReservaReglas.AgregarEventoAsync(db, reserva, TiposEventoCodigo.Vencimiento, OrigenesEventoCodigo.Sistema, null,
                "Terminó el plazo de aprobación", "Se liberó el cupo y se anuló la autorización",
                new
                {
                    EstadoAnterior = EstadosReservaCodigo.Pendiente,
                    EstadoNuevo = EstadosReservaCodigo.Vencida,
                    AutorizacionesAnuladas = anuladas,
                    MensajeCliente = "Tu solicitud venció sin aprobación. No se realizó ningún cobro."
                }, ct);

            ReservaReglas.AgregarAviso(db, reserva, $"Tu solicitud de reserva #{reserva.Id} venció sin aprobación. No se realizó ningún cobro.");

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
