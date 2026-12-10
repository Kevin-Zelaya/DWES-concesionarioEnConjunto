using System.Text.Json.Serialization;
using APIAlquilerVehiculos.GraphQL;
using APIAlquilerVehiculos.GraphQL.Types;
using APIAlquilerVehiculos.Infrastructure;
using APIAlquilerVehiculos.Infrastructure.AutenticationJWTAutorization;
using APIAlquilerVehiculos.Seed;
using APIAlquilerVehiculos.Services;
using APIAlquilerVehiculos.Services.Auth;
using APIAlquilerVehiculos.Validators.Auth;
using FluentValidation;
using FluentValidation.AspNetCore;
using HotChocolate;
using HotChocolate.AspNetCore;
using HotChocolate.Types;
using Microsoft.Extensions.Options;
using Serilog;
using APIAlquilerVehiculos.Configuration;
using APIAlquilerVehiculos.Repositories.Marcas;
using APIAlquilerVehiculos.Services.Marcas;
using APIAlquilerVehiculos.Configuration.Initializers;
using APIAlquilerVehiculos.Extensions;
using APIAlquilerVehiculos.Services.hubs;
using APIAlquilerVehiculos.Validators.Auth.Documentos;

var builder = WebApplication.CreateBuilder(args);

// ======= Logger de Serilog =============
Console.OutputEncoding = System.Text.Encoding.UTF8;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/productos-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();
// Integrar Serilog con ASP.NET Core
builder.Host.UseSerilog();
Log.Information("Iniciando aplicación...");

// ======= Configuración de Swagger ==========
builder.Services.AddEndpointsApiExplorer();
builder.AddCustomSwagger();

// ======= Registrando controladores ==========
builder.Services.AddControllers(options =>
{
    options.RespectBrowserAcceptHeader = true;
    options.ReturnHttpNotAcceptable = true;
}).AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        );
    });;
// ======= Configuración de la API ==========
// Enlaza la sección "Api" de appsettings con ApiConfig.
// Sin esto, IOptions<ApiConfig> devuelve los valores por defecto de la clase
// (shouldRecreateDb = false) aunque appsettings.Development.json diga true.
builder.Services.AddOptions<ApiConfig>()
    .Bind(builder.Configuration.GetSection(ApiConfig.SectionName));

// Configuración de QuestPDF
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
// ======= Infraestructura ==========
builder.Services
    .AddDatabases(builder.Configuration)
    .AddServices(builder.Configuration)
    .AddRepositories()
    .AddAuthenticationConfing(builder.Configuration)
    .AddBackground()
    .AddStorage()
    .AddRedisConnection(builder.Configuration)
    .AddMemoryCache()
    .AddCassandraConnection(builder.Configuration)
    .AddMemoryCache()
    .AddSignalR();

builder.Services.AddSignalR();

// ======= GraphQL (RF-41: API de administración, solo lectura) ==========
var graphQLBuilder = builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddType<VehiculoAdminType>()
    .AddType<ClienteAdminType>()
    .AddType<LineaReservaAdminType>()
    .AddType<PagoAdminType>()
    .AddType<ReservaAdminType>()
    .AddType<VehiculoMantenimientoType>()
    .AddType<FacturacionCategoriaMesType>()
    .AddAuthorization()
    .ModifyRequestOptions(options =>
        options.IncludeExceptionDetails = builder.Environment.IsDevelopment());

// La introspección expone el esquema completo: solo en desarrollo
if (!builder.Environment.IsDevelopment())
{
    graphQLBuilder.DisableIntrospection();
}

builder.Services.AddValidatorsFromAssemblyContaining<Program>();
builder.Services.AddFluentValidationAutoValidation();

// Registrar el inicializador de Cassandra
builder.Services.AddSingleton<CassandraInitializer>();

// Registrar el filtro de acción ValidateOficeHoursExtension
// Esto permite que el filtro se inyecte en los controladores y se aplique a las acciones que lo requieran
// Se usa para validar si la oficina está abierta antes de ejecutar ciertas acciones del controlador
// Vasta con agregar el atributo [ValidateOficeHoursExtension] en el controlador o acción deseada
builder.Services.AddScoped<ValidateOficeHoursExtension>();

// ======= MIDDLEWARES ==========

var app = builder.Build();

// Crear las tablas necesarias en Cassandra
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider
        .GetRequiredService<CassandraInitializer>();

    initializer.Initialize();
}
app.UseGlobalExceptionHandler();
var apiConfig = app.Services
    .GetRequiredService<IOptions<ApiConfig>>()
    .Value;

// Inicializar bases de datos
// await app.InitializeDatabasesAsync();

if (apiConfig.shouldRecreateDb)
{
    await app.RecreateDatabasesAsync();
    app.InitializeStorage(true);
}
else
{
    await app.InitializeDatabasesAsync();
}
// Seed de Usuarios
// esto se debe controlar de otra forma por el modo desarrollo y producción
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider
        .GetRequiredService<ILogger<Program>>();

    await UserRoleSeeder.SeedIdentityAsync(
        scope.ServiceProvider,
        logger
    );
    await CatalogoSeeder.SeedMarcasAsync(
        scope.ServiceProvider,
        logger
    );
    await CatalogoSeeder.SeedPolizasAsync(
        scope.ServiceProvider,
        logger
    );
    await CatalogoSeeder.SeedVehiculosAsync(
        scope.ServiceProvider,
        logger,
        1
    );
    await CatalogoSeeder.SeedExtrasAsync(
        scope.ServiceProvider,
        logger
    );
    await CatalogoSeeder.SeedRecargosAsync(
        scope.ServiceProvider,
        logger
    );
}
//app.UseHttpsRedirection();

// Permite lectura de archivos estáticos
app.UseStaticFiles();

// ======= AUTHENTICATION - AUTHORIZATION ==========
app.UseAuthentication();  // Primero: quien eres?
app.UseAuthorization();   // Segundo: que puedes hacer?

// Documentacón solo en Desarrollo
if (app.Environment.IsDevelopment())
{
    //app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "API Alquiler Vehículos v1"));
}
// ======= Buscar todos los controladores ==========
app.MapHub<CocheHubs>("/hubs/coche");
app.MapControllers();
app.MapGraphQL();


// TODO: Falta vaciar la BD en el caso de Mongo
Console.ForegroundColor = ConsoleColor.Blue;
Console.WriteLine("==============================================");
Console.WriteLine("                Concesionario                  ");
Console.WriteLine("==============================================");
Console.ResetColor();


Console.WriteLine($"  Entorno:          {app.Environment.EnvironmentName}");
Console.WriteLine($"  Swagger:          http://localhost:5017/swagger");
Console.WriteLine($"  Reconstruir Db:   {(apiConfig.shouldRecreateDb ? "Sí" : "No")}");

Console.ForegroundColor = ConsoleColor.Blue;
Console.WriteLine("==============================================");
Console.ResetColor();
Console.WriteLine();
app.Run();
