
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cassandra;
using Moq;
using NUnit.Framework;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.Cassandra;

using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using APIAlquilerVehiculos.Configuration.Initializers;

namespace APIAlquilerVehiculos.Test.Services.Test.Cassandra;

[TestFixture]
public class EstadisticasServiceTests
{
    private CassandraContainer _container = null!;
    private global::Cassandra.ICluster _cluster = null!;
    private global::Cassandra.ISession _session = null!;

    private Mock<IVehiculosRepository> _vehiculosRepositoryMock = null!;
    private Mock<IReservaRepository> _reservaRepositoryMock = null!;

    private EstadisticasService _service = null!;

    private const string Keyspace = "test_estadisticas";

    // =========================
    // Configuración de Cassandra
    // =========================

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _container = new CassandraBuilder("cassandra:5.0.9")
            .Build();

        await _container.StartAsync();

        _cluster = Cluster.Builder()
            .AddContactPoint(_container.Hostname)
            .WithPort(_container.GetMappedPublicPort(9042))
            .Build();

        var adminSession = _cluster.Connect();

        var cql = $@"
            CREATE KEYSPACE IF NOT EXISTS {Keyspace}
            WITH replication = {{
                'class': 'SimpleStrategy',
                'replication_factor': 1
            }}";

        await adminSession.ExecuteAsync(new SimpleStatement(cql));

        _session = _cluster.Connect(Keyspace);

        // Creamos las tablas usando el inicializador de la aplicación.
        var initializer = new CassandraInitializer(_session);
        initializer.Initialize();

        adminSession.Dispose();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _session?.Dispose();
        _cluster?.Dispose();

        if (_container != null)
            await _container.DisposeAsync();
    }

    // =========================
    // Configuración de los tests
    // =========================

    [SetUp]
    public void SetUp()
    {
        _vehiculosRepositoryMock =
            new Mock<IVehiculosRepository>();

        _reservaRepositoryMock =
            new Mock<IReservaRepository>();

        _service = new EstadisticasService(
            _session,
            NullLogger<EstadisticasService>.Instance,
            _vehiculosRepositoryMock.Object,
            _reservaRepositoryMock.Object);
    }

    // =========================
    // Helpers
    // =========================

    private static Vehiculo CrearVehiculo()
    {
        return new Vehiculo();
    }

    private static Reserva CrearReserva(string vehiculoId)
    {
        return new Reserva
        {
            VehiculoId = vehiculoId
        };
    }

    private async Task InsertarEventoAsync(
        DateOnly dia,
        string tipoEvento,
        string modelo,
        string categoria,
        List<string> polizas)
    {
        var insert = _session.Prepare(@"
            INSERT INTO eventos_por_dia (
                fecha_dia,
                fecha_evento,
                evento_id,
                reserva_id,
                codigo_referencia,
                tipo_evento,
                vehiculo_id,
                modelo,
                categoria,
                polizas,
                fecha_recogida,
                fecha_devolucion
            )
            VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        ");

        var fechaEvento = dia.ToDateTime(
            new TimeOnly(12, 0),
            DateTimeKind.Utc);

        var fechaDia = new LocalDate(
            dia.Year,
            dia.Month,
            dia.Day);

        await _session.ExecuteAsync(
            insert.Bind(
                fechaDia,
                fechaEvento,
                Guid.NewGuid(),
                1L,
                "TEST-001",
                tipoEvento,
                "VEH-001",
                modelo,
                categoria,
                polizas,
                fechaEvento,
                fechaEvento.AddDays(2)));
    }

    // =========================
    // Calcular estadísticas
    // =========================

    [Test]
    public async Task CalcularEstadisticasReservasMesAsync_CalculaCorrectamenteTodasLasEstadisticas()
    {
        // Arrange
        var mes = new DateOnly(2026, 3, 1);

        // Dos vehículos en la flota.
        _vehiculosRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Vehiculo>
            {
                CrearVehiculo(),
                CrearVehiculo()
            });

        // Una reserva ocupa un vehículo cada día.
        _reservaRepositoryMock
            .Setup(r => r.GetReservasParaEstadisticasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva>
            {
                CrearReserva("VEH-001")
            });

        // Eventos de reserva creada.
        await InsertarEventoAsync(
            mes,
            "ReservaCreada",
            "Toyota Corolla",
            "Compacto",
            new List<string> { "Seguro básico", "Seguro premium" });

        await InsertarEventoAsync(
            mes,
            "ReservaCreada",
            "Toyota Corolla",
            "Compacto",
            new List<string> { "Seguro básico" });

        await InsertarEventoAsync(
            mes,
            "ReservaCreada",
            "Seat León",
            "Compacto",
            new List<string> { "Seguro premium" });

        // Eventos de vehículos recogidos.
        await InsertarEventoAsync(
            mes,
            "VehiculoRecogido",
            "Toyota Corolla",
            "SUV",
            new List<string>());

        await InsertarEventoAsync(
            mes,
            "VehiculoRecogido",
            "Seat León",
            "SUV",
            new List<string>());

        await InsertarEventoAsync(
            mes,
            "VehiculoRecogido",
            "Seat León",
            "Berlina",
            new List<string>());

        // Act
        await _service.CalcularEstadisticasReservasMesAsync(mes);

        // Assert
        var modelos = await _service.ObtenerEstadisticasModelosAsync(mes);
        var polizas = await _service.ObtenerEstadisticasPolizasAsync(mes);
        var categorias = await _service.ObtenerEstadisticasCategoriasAsync(mes);
        var ocupacion = await _service.ObtenerEstadisticasOcupacionAsync(mes);

        Assert.Multiple(() =>
        {
            // Modelos
            Assert.That(modelos, Has.Count.EqualTo(2));
            Assert.That(
                modelos.Single(x => x.Modelo == "Toyota Corolla").TotalReservas,
                Is.EqualTo(2));
            Assert.That(
                modelos.Single(x => x.Modelo == "Seat León").TotalReservas,
                Is.EqualTo(1));

            // Pólizas
            Assert.That(polizas, Has.Count.EqualTo(2));
            Assert.That(
                polizas.Single(x => x.Poliza == "Seguro básico").TotalContrataciones,
                Is.EqualTo(2));
            Assert.That(
                polizas.Single(x => x.Poliza == "Seguro premium").TotalContrataciones,
                Is.EqualTo(2));

            // Categorías
            Assert.That(categorias, Has.Count.EqualTo(2));
            Assert.That(
                categorias.Single(x => x.Categoria == "SUV").TotalAlquileres,
                Is.EqualTo(2));
            Assert.That(
                categorias.Single(x => x.Categoria == "Berlina").TotalAlquileres,
                Is.EqualTo(1));

            // Ocupación
            Assert.That(ocupacion, Has.Count.EqualTo(31));
            Assert.That(ocupacion.First().TotalVehiculos, Is.EqualTo(2));
            Assert.That(ocupacion.First().VehiculosOcupados, Is.EqualTo(1));
            Assert.That(ocupacion.First().PorcentajeOcupacion, Is.EqualTo(50));
        });
    }

    // =========================
    // Ocupación sin vehículos
    // =========================

    [Test]
    public async Task CalcularEstadisticasReservasMesAsync_SinVehiculos_PorcentajeOcupacionEsCero()
    {
        // Arrange
        var mes = new DateOnly(2026, 4, 1);

        _vehiculosRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Vehiculo>());

        _reservaRepositoryMock
            .Setup(r => r.GetReservasParaEstadisticasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva>());

        // Act
        await _service.CalcularEstadisticasReservasMesAsync(mes);

        var ocupacion =
            await _service.ObtenerEstadisticasOcupacionAsync(mes);

        // Assert
        Assert.That(ocupacion, Has.Count.EqualTo(30));

        Assert.Multiple(() =>
        {
            Assert.That(ocupacion[0].TotalVehiculos, Is.EqualTo(0));
            Assert.That(ocupacion[0].VehiculosOcupados, Is.EqualTo(0));
            Assert.That(ocupacion[0].PorcentajeOcupacion, Is.EqualTo(0));
        });
    }

    // =========================
    // Consultas por mes
    // =========================

    [Test]
    public async Task ObtenerEstadisticasModelosAsync_CuandoNoHayDatos_DevuelveListaVacia()
    {
        // Arrange
        var mes = new DateOnly(2026, 5, 1);

        // Act
        var resultado =
            await _service.ObtenerEstadisticasModelosAsync(mes);

        // Assert
        Assert.That(resultado, Is.Empty);
    }

    [Test]
    public async Task ObtenerEstadisticasPolizasAsync_CuandoNoHayDatos_DevuelveListaVacia()
    {
        // Arrange
        var mes = new DateOnly(2026, 6, 1);

        // Act
        var resultado =
            await _service.ObtenerEstadisticasPolizasAsync(mes);

        // Assert
        Assert.That(resultado, Is.Empty);
    }

    [Test]
    public async Task ObtenerEstadisticasCategoriasAsync_CuandoNoHayDatos_DevuelveListaVacia()
    {
        // Arrange
        var mes = new DateOnly(2026, 7, 1);

        // Act
        var resultado =
            await _service.ObtenerEstadisticasCategoriasAsync(mes);

        // Assert
        Assert.That(resultado, Is.Empty);
    }

    [Test]
    public async Task ObtenerEstadisticasOcupacionAsync_CuandoNoHayDatos_DevuelveListaVacia()
    {
        // Arrange
        var mes = new DateOnly(2026, 8, 1);

        // Act
        var resultado =
            await _service.ObtenerEstadisticasOcupacionAsync(mes);

        // Assert
        Assert.That(resultado, Is.Empty);
    }
}
