using System;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Repository.Test.Reservas;

/// <summary>
/// Tests de integración de <see cref="ReservaRepository"/> que completan los de <c>ReservaRepositoryTests</c>:
/// consulta para estadísticas, comprobación de reservas activas de un vehículo y el control de
/// concurrencia optimista (RowVersion / xmin) al actualizar.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ReservaRepositoryEstadisticasTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private ReservaRepository _repository = null!;

    private Cliente _cliente = null!;
    private Vehiculo _vehiculo = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("reservas_estadisticas_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        await _postgres.StartAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _context = new AppDbContext(options);

        await _context.Database.EnsureDeletedAsync();
        await _context.Database.EnsureCreatedAsync();

        await CrearClienteYVehiculoAsync();

        _repository = new ReservaRepository(_context);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _postgres.DisposeAsync();
    }

    // =========================
    // GetReservasParaEstadisticasAsync
    // =========================

    [Test]
    public async Task GetReservasParaEstadisticasAsync_ReturnsOnlyValidReservasThatOverlapTheRange()
    {
        // Arrange: rango de consulta = todo enero de 2027
        var inicio = Utc(2027, 1, 1);
        var fin = Utc(2027, 2, 1);

        await AddReservasAsync(
            // Entran: se solapan con enero y su estado cuenta para estadísticas
            CrearReserva("EST001", Estado.Confirmada, Utc(2027, 1, 5), Utc(2027, 1, 8)),
            CrearReserva("EST002", Estado.Finalizada, Utc(2026, 12, 30), Utc(2027, 1, 2)),
            // No entran por el estado
            CrearReserva("EST003", Estado.Cancelada, Utc(2027, 1, 5), Utc(2027, 1, 8)),
            CrearReserva("EST004", Estado.Caducada, Utc(2027, 1, 5), Utc(2027, 1, 8)),
            CrearReserva("EST005", Estado.NoPresentado, Utc(2027, 1, 5), Utc(2027, 1, 8)),
            // No entran por las fechas (antes y después del rango)
            CrearReserva("EST006", Estado.Confirmada, Utc(2026, 12, 1), Utc(2026, 12, 5)),
            CrearReserva("EST007", Estado.Confirmada, Utc(2027, 2, 1), Utc(2027, 2, 5)));

        // Act
        var result = await _repository.GetReservasParaEstadisticasAsync(inicio, fin);

        // Assert
        Assert.That(result.Select(r => r.CodigoRefencia).OrderBy(c => c),
            Is.EqualTo(new[] { "EST001", "EST002" }));
    }

    // =========================
    // ExistenReservasActivasAsync
    // =========================

    // Los tres estados "vivos" bloquean el vehículo
    [TestCase(Estado.Pendiente)]
    [TestCase(Estado.Confirmada)]
    [TestCase(Estado.EnCurso)]
    public async Task ExistenReservasActivasAsync_WhenVehiculoHasLiveReserva_ReturnsTrue(Estado estado)
    {
        // Arrange
        await AddReservasAsync(CrearReserva("ACT001", estado, Utc(2027, 1, 5), Utc(2027, 1, 8)));

        // Act
        var result = await _repository.ExistenReservasActivasAsync(_vehiculo);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task ExistenReservasActivasAsync_WhenOnlyClosedReservas_ReturnsFalse()
    {
        // Arrange
        await AddReservasAsync(
            CrearReserva("ACT002", Estado.Finalizada, Utc(2027, 1, 5), Utc(2027, 1, 8)),
            CrearReserva("ACT003", Estado.Cancelada, Utc(2027, 1, 10), Utc(2027, 1, 12)));

        // Act
        var result = await _repository.ExistenReservasActivasAsync(_vehiculo);

        // Assert
        Assert.That(result, Is.False);
    }

    // =========================
    // Concurrencia (método privado UpdateAsync)
    // =========================

    [Test]
    public async Task UpdateNotaAsync_WhenRowVersionIsStale_ThrowsDbUpdateConcurrencyException()
    {
        // Arrange
        var reserva = CrearReserva("CON001", Estado.Confirmada, Utc(2027, 1, 5), Utc(2027, 1, 8));
        await AddReservasAsync(reserva);

        // Simulamos que otro usuario leyó la reserva antes de un cambio: su RowVersion ya no coincide
        var rowVersionAntigua = reserva.RowVersion + 1;
        var request = new ReservaUpdateNotaRequestDto("Nota concurrente", rowVersionAntigua);

        // Act + Assert: el repositorio registra el error y relanza la excepción
        Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            async () => await _repository.UpdateNotaAsync("CON001", request));
    }

    // =========================
    // Helpers
    // =========================

    private static DateTime Utc(int y, int m, int d) => new(y, m, d, 10, 0, 0, DateTimeKind.Utc);

    private async Task AddReservasAsync(params Reserva[] reservas)
    {
        _context.Reservas.AddRange(reservas);
        await _context.SaveChangesAsync();
    }

    private Reserva CrearReserva(string codigo, Estado estado, DateTime recogida, DateTime devolucion) => new()
    {
        CodigoRefencia = codigo,
        ClienteId = _cliente.Id,
        VehiculoId = _vehiculo.Id,
        Categoria = CategoriaEnum.Coupe,
        FechaCreacion = DateTime.UtcNow,
        FechaRecogida = recogida,
        FechaDevolucion = devolucion,
        Estado = estado,
        PrecioTotal = 100m
    };

    private async Task CrearClienteYVehiculoAsync()
    {
        _cliente = new Cliente
        {
            Usuario = new Usuario
            {
                UserName = "estadisticas@test.local",
                NormalizedUserName = "ESTADISTICAS@TEST.LOCAL",
                Email = "estadisticas@test.local",
                NormalizedEmail = "ESTADISTICAS@TEST.LOCAL",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            },
            Nombre = "Cliente",
            Apellidos = "Estadísticas",
            FechaNacimiento = new DateTime(1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
            Dni = "12345678Z",
            NumeroPermisoConducir = "X1234567",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActivo = true
        };

        var marca = new Marca { Nombre = "Toyota", Wb = "https://toyota.es", Pais = "Japón", Activo = true };

        _context.Clientes.Add(_cliente);
        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        _vehiculo = new Vehiculo
        {
            Matricula = "1234ABC",
            MarcaId = marca.Id,
            Modelo = "Corolla",
            Acriss = "CDMR",
            categoria = CategoriaEnum.Coupe,
            Concesionario_id = 1,
            precioPorDia = 35m,
            Color = "Blanco",
            Combustible = CombustibleEnum.Gasolina,
            Maletero = 400,
            NumeroPlazas = 5,
            Autonomia = 600,
            Album = new Album { Active = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            Estado = EstadoEnum.Disponible,
            UltimaRevision = DateTime.UtcNow,
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Vehiculos.Add(_vehiculo);
        await _context.SaveChangesAsync();
    }
}
