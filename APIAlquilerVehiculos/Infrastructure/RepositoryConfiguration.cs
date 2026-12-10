using APIAlquilerVehiculos.Repositories.Clientes;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
using APIAlquilerVehiculos.Repositories.Pagos;
using APIAlquilerVehiculos.Repositories.Taller;
using APIAlquilerVehiculos.Repositories.Trabajadores;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using Serilog;
using APIAlquilerVehiculos.Repositories.Marcas;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Clase de cracion de instancias para repositorios
/// </summary>
[ExcludeFromCodeCoverage]
public static class RepositoryConfiguration
{
    public static IServiceCollection AddRepositories(
        this IServiceCollection services
    )
    {
        Log.Information("Configurando servicios...");
        // Reservas
        services.AddScoped<IReservaRepository, ReservaRepository>();
        services.AddScoped<ILineaReservaRepository, LineaReservaRepository>();
        services.AddScoped<IExtraRepository, ExtraRepository>();
        services.AddScoped<IRecargoRepository, RecargoRepository>();
        services.AddScoped<IPolizaRepository, PolizaRepository>();
        services.AddScoped<IVehiculosRepository, VehiculoRepository>();
        services.AddScoped<ITrabajadorRepository, TrabajadorRepository>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IParteRepository, ParteRepository>();
        services.AddScoped<IPagoRepository, PagoRepository>();
        // Vehiculos
        services.AddScoped<IVehiculosRepository, VehiculoRepository>();
        services.AddScoped<IParteRepository, ParteRepository>();
        services.AddScoped<IMarcaRepository, MarcaRepository>();
        services.AddScoped<IImagenRepository, ImagenRepository>();
        return services;
    }
}