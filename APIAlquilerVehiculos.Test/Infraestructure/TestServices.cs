using APIAlquilerVehiculos.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace APIAlquilerVehiculos.Tests.Infrastructure;

public static class 
    TestServices
{
    public static ServiceProvider Build(string connectionString)
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddMemoryCache();
        
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddRepositories();
        services.AddServices();

        return services.BuildServiceProvider();
    }
}