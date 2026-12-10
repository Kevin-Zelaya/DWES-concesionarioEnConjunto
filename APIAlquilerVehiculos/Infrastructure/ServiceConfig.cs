using APIAlquilerVehiculos.Configuration;
using APIAlquilerVehiculos.Services;
using APIAlquilerVehiculos.Services.Admin;
using APIAlquilerVehiculos.Services.Auth;
using APIAlquilerVehiculos.Services.Clientes;
using APIAlquilerVehiculos.Services.Email;
using APIAlquilerVehiculos.Services.Pagos;
using APIAlquilerVehiculos.Services.Taller;
using APIAlquilerVehiculos.Services.Trabajadores;
using Serilog;
using APIAlquilerVehiculos.Services.Cassandra;
using APIAlquilerVehiculos.Services.Marcas;
using APIAlquilerVehiculos.Services.Usuarios;
using APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using APIAlquilerVehiculos.Services.Vehiculo;
using APIAlquilerVehiculos.Services.Reservas;
using System.Diagnostics.CodeAnalysis;
namespace APIAlquilerVehiculos.Infrastructure;

/// <summary>
/// Clase de cracion de instancias para servicios
/// </summary>
[ExcludeFromCodeCoverage]
public static class ServiceConfig
{
    public static IServiceCollection AddServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        Log.Information("Configurando servicios...");
        // Reservas
        services.AddScoped<IReservaService, ReservaService>();
        services.AddScoped<ILineaReservaService, LineaReservaService>();
        services.AddScoped<ILineaReservaFactory, LineaReservaFactory>();
        services.AddScoped<ICache, RedisCache>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IClienteService, ClienteService>();
        services.AddScoped<ITrabajadorService, TrabajadorService>();
        services.AddScoped<IDisponibilidadService, DisponibilidadService>();
        services.AddScoped<IParteService, ParteService>();
        services.AddScoped<IPasarelaPago, PasarelaPagoSimulada>();
        services.AddScoped<IPagoService, PagoService>();
        services.AddScoped<IPagoCoordinador, PagoCoordinador>();
        services.AddScoped<ICifradorTarjeta, CifradorTarjeta>();
        services.AddSingleton<IncidenciaService>();
        services.AddScoped<IExtraService, ExtraService>();
        services.AddScoped<IPolizaService, PolizaService>();
        services.AddScoped<IRecargoService, RecargoService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<INotificationService, NotificationService>();    
        
        // Email
        services.AddOptions<EmailSettings>()
            .Bind(configuration.GetSection(EmailSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IEmailQueue, EmailQueue>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<INotificationEmailService, NotificationEmailService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IFacturaService, FacturaService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddSingleton<IReservaEventoService, ReservaEventoService>();
        services.AddScoped<IEstadisticasService, EstadisticasService>();
        services.AddScoped<EmailTemplates>();
        services.AddScoped<IMarcaService, MarcaService>();
        services.AddScoped<IAdminGraphQLService, AdminGraphQLService>();
        //vehiculos
        services.AddScoped<IVehiculoService, VehiculoService>();
        return services;
    }
}