using APIAlquilerVehiculos.Services.Email;
using APIAlquilerVehiculos.Services.Cassandra;
using Serilog;

public static class BackgroundConfig
{
    public static IServiceCollection AddBackground(
        this IServiceCollection services
    )
    {
        Log.Information("Configurando servicios en segundo plano...");

        services.AddHostedService<ReservaBackgroundService>();
        services.AddHostedService<ReservaIncidenciaBackgroundService>();
        services.AddHostedService<EmailBackgroundWorker>();

        // Cálculo automático de estadísticas en Cassandra.
        services.AddHostedService<EstadisticasBackgroundService>();

        return services;
    }
}