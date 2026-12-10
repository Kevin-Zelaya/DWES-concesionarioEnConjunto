using System;
using System.Security.Claims;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.GraphQL;
using APIAlquilerVehiculos.GraphQL.Types;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Admin;
using APIAlquilerVehiculos.Tests.Infrastructure;
using FluentAssertions;
using HotChocolate;
using HotChocolate.Execution;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.GraphQL.Test;

/// <summary>
/// Tests de integración del esquema GraphQL de administración (RF-41).
/// Ejecutan queries reales contra un executor de HotChocolate con PostgreSQL
/// en Testcontainers, igual que en producción.
/// </summary>
[TestFixture]
[NonParallelizable]
public class GraphQLTests
{
    private PostgreSqlContainer _postgres = null!;
    private ServiceProvider _serviceProvider = null!;
    private IServiceScope _scope = null!;
    private AppDbContext _context = null!;
    private IRequestExecutor _executor = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("graphql_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        await _postgres.StartAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        var connectionString = _postgres.GetConnectionString();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        _context = new AppDbContext(options);

        await _context.Database.EnsureDeletedAsync();
        await TestMigrationHelper.InitializeTestDatabaseAsync(_context);

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddDbContext<AppDbContext>(o =>
            o.UseNpgsql(connectionString));

        services.AddScoped<IAdminGraphQLService, AdminGraphQLService>();

        services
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
            .ModifyRequestOptions(o => o.IncludeExceptionDetails = true);

        _serviceProvider = services.BuildServiceProvider();
        _scope = _serviceProvider.CreateScope();

        _executor = await _scope.ServiceProvider
            .GetRequiredService<IRequestExecutorProvider>()
            .GetExecutorAsync();
    }

    [TearDown]
    public async Task TearDown()
    {
        _scope.Dispose();
        await _serviceProvider.DisposeAsync();
        await _context.DisposeAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _postgres.DisposeAsync();
    }

    /// <summary>
    /// Crea un ClaimsPrincipal fake con el rol indicado para tests de autorización.
    /// </summary>
    private static ClaimsPrincipal CreatePrincipal(string role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, "test.user"),
            new Claim(ClaimTypes.Role, role)
        ], "test");

        return new ClaimsPrincipal(identity);
    }

    private static ClaimsPrincipal CreateAdminPrincipal() =>
        CreatePrincipal(Roles.Administrador);

    private static IOperationRequest BuildAuthorizedRequest(string query) =>
        OperationRequestBuilder.New()
            .SetDocument(query)
            .AddGlobalState(nameof(ClaimsPrincipal), CreateAdminPrincipal())
            .Build();

    // ===================== Queries =====================

    [Test]
    public async Task Query_ReservasPorPeriodo_ReturnsReservationsWithVehicleAndClient()
    {
        // Arrange
        var (cliente, vehiculo) = await SeedClienteConVehiculoAsync();
        await SeedReservaAsync(cliente, vehiculo, "RES001",
            new DateTime(2026, 6, 10, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var result = await _executor.ExecuteAsync(BuildAuthorizedRequest("""
            query {
                reservasPorPeriodo(desde: "2026-06-01", hasta: "2026-06-30") {
                    id
                    codigoReferencia
                    estado
                    precioTotal
                    vehiculo { matricula marca modelo }
                    cliente { nombre apellidos email }
                }
            }
            """));

        // Assert
        var json = result.ToJson();
        json.Should().Contain("RES001");
        json.Should().Contain("1234ABC");
        json.Should().Contain("Toyota");
        json.Should().Contain("Cliente");
        json.Should().Contain("De Prueba");
    }

    [Test]
    public async Task Query_ReservasPorPeriodo_FiltersByPeriod()
    {
        // Arrange
        var (cliente, vehiculo) = await SeedClienteConVehiculoAsync();

        await SeedReservaAsync(cliente, vehiculo, "DENTRO",
            new DateTime(2026, 6, 10, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc));

        await SeedReservaAsync(cliente, vehiculo, "FUERA",
            new DateTime(2026, 8, 10, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 8, 12, 10, 0, 0, DateTimeKind.Utc));

        // Act
        var result = await _executor.ExecuteAsync(BuildAuthorizedRequest("""
            query {
                reservasPorPeriodo(desde: "2026-06-01", hasta: "2026-06-30") {
                    codigoReferencia
                }
            }
            """));

        // Assert
        var json = result.ToJson();
        json.Should().Contain("DENTRO");
        json.Should().NotContain("FUERA");
    }

    [Test]
    public async Task Query_ReservasPorPeriodo_InvalidDate_ReturnsError()
    {
        // Act
        var result = await _executor.ExecuteAsync(BuildAuthorizedRequest("""
            query {
                reservasPorPeriodo(desde: "fecha-mala", hasta: "2026-06-30") {
                    id
                }
            }
            """));

        // Assert
        var json = result.ToJson();
        json.Should().Contain("Formato de fecha inválido");
    }

    [Test]
    public async Task Query_VehiculosEnMantenimiento_ReturnsVehicleWithOpenParte()
    {
        // Arrange
        var (_, vehiculo) = await SeedClienteConVehiculoAsync();
        vehiculo.Estado = EstadoEnum.EnMantenimiento;
        await _context.SaveChangesAsync();

        var trabajador = await SeedTrabajadorAsync();

        _context.Partes.Add(new Parte
        {
            VehiculoId = vehiculo.Id!,
            QuienLoTramitaId = trabajador.Id,
            Descripcion = "Cambio de embrague",
            Estado = EstadoParte.Abierto,
            FechaApertura = new DateTime(2026, 5, 20, 9, 0, 0, DateTimeKind.Utc)
        });
        await _context.SaveChangesAsync();

        // Act
        var result = await _executor.ExecuteAsync(BuildAuthorizedRequest("""
            query {
                vehiculosEnMantenimiento {
                    vehiculo { matricula modelo estado }
                    fechaEntrada
                    descripcionParte
                }
            }
            """));

        // Assert
        var json = result.ToJson();
        json.Should().Contain("1234ABC");
        json.Should().Contain("EnMantenimiento");
        json.Should().Contain("Cambio de embrague");
    }

    [Test]
    public async Task Query_FacturacionPorCategoriaYMes_ReturnsApprovedPayments()
    {
        // Arrange
        var (cliente, vehiculo) = await SeedClienteConVehiculoAsync();
        var reserva = await SeedReservaAsync(cliente, vehiculo, "FACT01",
            new DateTime(2026, 6, 10, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc));

        _context.Pagos.Add(new Pago
        {
            ReservaId = reserva.Id,
            Importe = 210m,
            Estado = EstadoPago.Completado,
            MarcaTarjeta = MarcaTarjeta.Visa,
            Fecha = new DateTime(2026, 6, 11, 12, 0, 0, DateTimeKind.Utc),
            UltimosCuatroDigitos = "1234",
            TarjetaCifrada = "cifrado",
            ReferenciaPasarela = "REF123"
        });

        // Pago rechazado: no debe aparecer en la facturación
        _context.Pagos.Add(new Pago
        {
            ReservaId = reserva.Id,
            Importe = 999m,
            Estado = EstadoPago.Fallido,
            MarcaTarjeta = MarcaTarjeta.Mastercard,
            Fecha = new DateTime(2026, 6, 11, 13, 0, 0, DateTimeKind.Utc),
            UltimosCuatroDigitos = "9999",
            TarjetaCifrada = "cifrado",
            ReferenciaPasarela = "REF999"
        });

        await _context.SaveChangesAsync();

        // Act
        var result = await _executor.ExecuteAsync(BuildAuthorizedRequest("""
            query {
                facturacionPorCategoriaYMes(desde: "2026-06-01", hasta: "2026-06-30") {
                    categoria
                    anio
                    mes
                    totalFacturado
                    numeroPagos
                }
            }
            """));

        // Assert
        var json = result.ToJson();
        json.Should().Contain("Coupe");
        json.Should().Contain("210");
        json.Should().NotContain("999");
    }

    [Test]
    public async Task Query_HistorialCliente_ReturnsReservationsWithLinesAndPayments()
    {
        // Arrange
        var (cliente, vehiculo) = await SeedClienteConVehiculoAsync();
        var reserva = await SeedReservaAsync(cliente, vehiculo, "HIST01",
            new DateTime(2026, 6, 10, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc));

        reserva.Lineas.Add(new LineaReserva
        {
            Tipo = TipoLinea.Vehiculo,
            Concepto = "Alquiler Coupe 2 días",
            Cantidad = 1,
            PrecioUnitario = 70m,
            TipoPrecio = TipoPrecio.Diario,
            Subtotal = 140m
        });

        _context.Pagos.Add(new Pago
        {
            ReservaId = reserva.Id,
            Importe = 140m,
            Estado = EstadoPago.Completado,
            MarcaTarjeta = MarcaTarjeta.Visa,
            Fecha = new DateTime(2026, 6, 10, 11, 0, 0, DateTimeKind.Utc),
            UltimosCuatroDigitos = "1234",
            TarjetaCifrada = "cifrado",
            ReferenciaPasarela = "REFHIST"
        });

        await _context.SaveChangesAsync();

        // Act
        var result = await _executor.ExecuteAsync(BuildAuthorizedRequest($$"""
            query {
                historialCliente(clienteId: {{cliente.Id}}) {
                    codigoReferencia
                    lineas { tipo concepto cantidad precioUnitario subtotal }
                    pagos { importe estado marcaTarjeta }
                }
            }
            """));

        // Assert
        var json = result.ToJson();
        json.Should().Contain("HIST01");
        json.Should().Contain("Alquiler Coupe 2 días");
        json.Should().Contain("Completado");
        json.Should().Contain("Visa");
        // Nunca se exponen datos sensibles de tarjeta
        json.Should().NotContain("TarjetaCifrada");
        json.Should().NotContain("ReferenciaPasarela");
    }

    // ===================== Autorización =====================

    [Test]
    public async Task Query_SinRolAutorizado_DevuelveError()
    {
        // Arrange: rol Cliente no está en la lista permitida del Query
        var request = OperationRequestBuilder.New()
            .SetDocument("""
                query {
                    vehiculosEnMantenimiento { vehiculo { matricula } }
                }
                """)
            .AddGlobalState(nameof(ClaimsPrincipal), CreatePrincipal(Roles.Cliente))
            .Build();

        // Act
        var result = await _executor.ExecuteAsync(request);

        // Assert
        var json = result.ToJson();
        json.Should().Contain("errors");
        json.Should().NotContain("1234ABC");
    }

    [Test]
    public async Task Query_SinAutenticacion_DevuelveError()
    {
        // Act: request sin ClaimsPrincipal
        var result = await _executor.ExecuteAsync("""
            query {
                vehiculosEnMantenimiento { vehiculo { matricula } }
            }
            """);

        // Assert
        var json = result.ToJson();
        json.Should().Contain("errors");
    }

    // ===================== Seed helpers =====================

    private async Task<(Cliente Cliente, Vehiculo Vehiculo)> SeedClienteConVehiculoAsync()
    {
        var cliente = new Cliente
        {
            Usuario = new Usuario
            {
                UserName = $"cliente.{Guid.NewGuid():N}@test.local",
                NormalizedUserName = $"CLIENTE.{Guid.NewGuid():N}@TEST.LOCAL",
                Email = $"cliente.{Guid.NewGuid():N}@test.local",
                NormalizedEmail = $"CLIENTE.{Guid.NewGuid():N}@TEST.LOCAL",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            },
            Nombre = "Cliente",
            Apellidos = "De Prueba",
            FechaNacimiento = new DateTime(1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
            Dni = "12345678Z",
            NumeroPermisoConducir = "X1234567",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActivo = true
        };

        var marca = new Marca
        {
            Nombre = "Toyota",
            Wb = "https://www.toyota.es",
            Pais = "Japón",
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Clientes.Add(cliente);
        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var vehiculo = new Vehiculo
        {
            Id = "VEH" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Matricula = "1234ABC",
            MarcaId = marca.Id,
            Modelo = "Corolla",
            Acriss = "CDMR",
            categoria = CategoriaEnum.Coupe,
            Concesionario_id = 1,
            precioPorDia = 70m,
            Color = "Blanco",
            Combustible = CombustibleEnum.Gasolina,
            Maletero = 400,
            NumeroPlazas = 5,
            Autonomia = 600,
            AlbumId = 1,
            Album = new(),
            Estado = EstadoEnum.Disponible,
            UltimaRevision = DateTime.UtcNow,
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Vehiculos.Add(vehiculo);
        await _context.SaveChangesAsync();

        return (cliente, vehiculo);
    }

    private async Task<Reserva> SeedReservaAsync(
        Cliente cliente,
        Vehiculo vehiculo,
        string codigoReferencia,
        DateTime fechaRecogida,
        DateTime fechaDevolucion)
    {
        var reserva = new Reserva
        {
            CodigoRefencia = codigoReferencia,
            ClienteId = cliente.Id,
            VehiculoId = vehiculo.Id,
            Categoria = CategoriaEnum.Coupe,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = fechaRecogida,
            FechaDevolucion = fechaDevolucion,
            Estado = Estado.Confirmada,
            PrecioTotal = 140m,
            Notas = "Reserva creada para tests GraphQL"
        };

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        return reserva;
    }

    private async Task<Trabajador> SeedTrabajadorAsync()
    {
        var usuario = new Usuario
        {
            UserName = $"trabajador.{Guid.NewGuid():N}@test.local",
            NormalizedUserName = $"TRABAJADOR.{Guid.NewGuid():N}@TEST.LOCAL",
            Email = $"trabajador.{Guid.NewGuid():N}@test.local",
            NormalizedEmail = $"TRABAJADOR.{Guid.NewGuid():N}@TEST.LOCAL",
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var trabajador = new Trabajador
        {
            Usuario = usuario,
            Nombre = "Trabajador",
            Apellidos = "De Prueba",
            Dni = "87654321X",
            FechaIngreso = DateTime.UtcNow,
            TipoTrabajador = TipoTrabajador.Operaciones,
            IsActivo = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Trabajadores.Add(trabajador);
        await _context.SaveChangesAsync();

        return trabajador;
    }
}