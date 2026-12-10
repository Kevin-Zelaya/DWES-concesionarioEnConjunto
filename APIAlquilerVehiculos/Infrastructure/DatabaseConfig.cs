using System.Diagnostics.CodeAnalysis;
using APIAlquilerVehiculos.Configuration;
using APIAlquilerVehiculos.Entities;
using Microsoft.EntityFrameworkCore;

[ExcludeFromCodeCoverage]
public static class DatabaseConfig
{
    public static IServiceCollection AddDatabases(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        //Log.Information("Configurando la base de datos...");
        var dbConfig = configuration
            .GetSection("DbConnections")
            .Get<DbConnectionsConfig>();
        services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(dbConfig!.Postgre.ConnectionStrings.DefaultConnection));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}