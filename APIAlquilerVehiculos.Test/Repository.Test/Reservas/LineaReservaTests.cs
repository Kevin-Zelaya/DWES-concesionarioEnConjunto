using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

[TestFixture]
[NonParallelizable]
public class LineaReservaRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private LineaReservaRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("lineas_test")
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

        _repository = new LineaReservaRepository(_context);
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
    // Helpers
    // =========================

    private static LineaReserva CrearLineaReservaValida(long reservaId)
    {
        return new LineaReserva
        {
            ReservaId = reservaId,
            Cantidad = 2
        };
    }

    private static Usuario CrearUsuarioValido(string email)
    {
        return new Usuario
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static Cliente CrearClienteValido()
    {
        var usuario = CrearUsuarioValido("cliente.test@reservas.local");

        return new Cliente
        {
            Usuario = usuario,
            Nombre = "Cliente",
            Apellidos = "De Prueba",
            FechaNacimiento = new DateTime(
                1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
            Dni = "12345678Z",
            Nie = null,
            Pasaporte = null,
            NumeroPermisoConducir = "X1234567",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActivo = true,
            DeletedAt = null
        };
    }

    private static Trabajador CrearTrabajadorValido(Usuario usuario)
    {
        return new Trabajador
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
    }

    private static Reserva CrearReservaValida(
        long clienteId,
        string codigoReferencia)
    {
        return new Reserva
        {
            CodigoRefencia = codigoReferencia,
            ClienteId = clienteId,
            Categoria = CategoriaEnum.Descapotable,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(
                2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
            FechaDevolucion = new DateTime(
                2026, 12, 12, 10, 0, 0, DateTimeKind.Utc),
            Estado = Estado.Confirmada,
            PrecioTotal = 105m,
            Notas = "Reserva creada para pruebas de integración"
        };
    }

    private async Task<Reserva> CrearReservaConClienteValidoAsync(
        string codigoReferencia)
    {
        var cliente = CrearClienteValido();

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(
            cliente.Id,
            codigoReferencia);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        return reserva;
    }

    // =========================
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_WhenLineaIsValid_SavesAndReturnsLinea()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync("ABC123");
        var linea = CrearLineaReservaValida(reserva.Id);

        // Act
        var result = await _repository.CreateAsync(linea);

        // Assert
        Assert.That(result.Id, Is.GreaterThan(0));

        var saved = await _context.Lineas
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == result.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.ReservaId, Is.EqualTo(reserva.Id));
            Assert.That(saved.Cantidad, Is.EqualTo(2));
        });
    }

    // =========================
    // CreateRangeAsync
    // =========================

    [Test]
    public async Task CreateRangeAsync_WhenLineasAreValid_AddsAllLineasToContext()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync("ABC123");

        var lineas = new List<LineaReserva>
        {
            CrearLineaReservaValida(reserva.Id),
            CrearLineaReservaValida(reserva.Id)
        };

        // Act
        var result = await _repository.CreateRangeAsync(lineas);

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));

        Assert.That(
            _context.ChangeTracker.Entries<LineaReserva>()
                .Count(e => e.State == EntityState.Added),
            Is.EqualTo(2));
    }

    // =========================
    // GetByIdAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenLineaExists_ReturnsLinea()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync("ABC123");

        var linea = CrearLineaReservaValida(reserva.Id);

        _context.Lineas.Add(linea);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(linea.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(linea.Id));
            Assert.That(result.ReservaId, Is.EqualTo(reserva.Id));
            Assert.That(result.Cantidad, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task GetByIdAsync_WhenLineaDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.GetByIdAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // GetByReservaIdAsync
    // =========================

    [Test]
    public async Task GetByReservaIdAsync_WhenLineasExist_ReturnsOnlyReservationLineas()
    {
        // Arrange
        var cliente = CrearClienteValido();

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva1 = CrearReservaValida(cliente.Id, "ABC123");
        var reserva2 = CrearReservaValida(cliente.Id, "DEF456");

        _context.Reservas.AddRange(reserva1, reserva2);
        await _context.SaveChangesAsync();

        var linea1 = CrearLineaReservaValida(reserva1.Id);
        var linea2 = CrearLineaReservaValida(reserva1.Id);
        var linea3 = CrearLineaReservaValida(reserva2.Id);

        _context.Lineas.AddRange(linea1, linea2, linea3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByReservaIdAsync(reserva1.Id);

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));

        Assert.That(
            result.All(l => l.ReservaId == reserva1.Id),
            Is.True);
    }

    [Test]
    public async Task GetByReservaIdAsync_WhenNoLineasExist_ReturnsEmptyList()
    {
        // Arrange
        const long reservaId = 999;

        // Act
        var result = await _repository.GetByReservaIdAsync(reservaId);

        // Assert
        Assert.That(result, Is.Empty);
    }

    // =========================
    // UpdateAsync
    // =========================

    [Test]
    public async Task UpdateAsync_WhenLineaExists_UpdatesCantidad()
    {
        // Arrange
        var cliente = CrearClienteValido();

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ABC123");

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var linea = CrearLineaReservaValida(reserva.Id);

        _context.Lineas.Add(linea);
        await _context.SaveChangesAsync();

        var updatedLinea = new LineaReserva
        {
            ReservaId = reserva.Id,
            Cantidad = 5
        };

        // Act
        var result = await _repository.UpdateAsync(
            linea.Id,
            updatedLinea);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Cantidad, Is.EqualTo(5));

        // El método no guarda los cambios.
        Assert.That(
            _context.Entry(result).State,
            Is.EqualTo(EntityState.Modified));
    }

    [Test]
    public async Task UpdateAsync_WhenLineaDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        var linea = new LineaReserva
        {
            Cantidad = 5
        };

        // Act
        var result = await _repository.UpdateAsync(id, linea);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenLineaExists_RemovesLineaFromContext()
    {
        // Arrange
        var cliente = CrearClienteValido();

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ABC123");

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var linea = CrearLineaReservaValida(reserva.Id);

        _context.Lineas.Add(linea);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.DeleteAsync(linea.Id);

        // Assert
        Assert.That(result, Is.True);

        Assert.That(
            _context.Entry(linea).State,
            Is.EqualTo(EntityState.Deleted));
    }

    [Test]
    public async Task DeleteAsync_WhenLineaDoesNotExist_ReturnsFalse()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.DeleteAsync(id);

        // Assert
        Assert.That(result, Is.False);
    }
}