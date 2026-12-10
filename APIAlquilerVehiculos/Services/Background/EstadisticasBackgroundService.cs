
using System.Diagnostics.CodeAnalysis;
using APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using Serilog;

namespace APIAlquilerVehiculos.Services.Cassandra;

[ExcludeFromCodeCoverage]
public class EstadisticasBackgroundService(
    IServiceScopeFactory scopeFactory,
    ILogger<EstadisticasBackgroundService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();

                var estadisticasService = scope.ServiceProvider
                    .GetRequiredService<IEstadisticasService>();

                var ahora = DateTime.Now;

                var mesActual = new DateOnly( ahora.Year, ahora.Month,1);

                Log.Information(
                    "[BACKGROUND-ESTADISTICAS] Calculando estadísticas del mes {Mes}.",
                    mesActual.ToString("dd/MM/yyyy"));

                await estadisticasService.CalcularEstadisticasReservasMesAsync(
                    mesActual,
                    ct);

                Log.Information(
                    "[BACKGROUND-ESTADISTICAS] Estadísticas actualizadas correctamente.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error al calcular las estadísticas automáticamente.");
            }
            await Task.Delay(TimeSpan.FromMinutes(1), ct);

            /*
            IMPLEMENTACIÓN REAL: EJECUCIÓN NOCTURNA A LAS 02:00.

            Sustituir la espera de un minuto por este bloque:

            var ahora = DateTime.Now;

            var siguienteEjecucion = ahora.Date.AddDays(1).AddHours(2);
            var espera = siguienteEjecucion - ahora;

            Log.Information(
                "[BACKGROUND-ESTADISTICAS] Próximo cálculo: {Fecha}",
                siguienteEjecucion);

            await Task.Delay(espera, ct);
            */
        }
    }
}
