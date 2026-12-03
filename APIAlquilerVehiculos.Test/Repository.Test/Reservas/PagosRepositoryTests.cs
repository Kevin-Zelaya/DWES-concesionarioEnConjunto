using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Repositories.Pagos;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

[TestFixture]
[NonParallelizable]
public class PagoRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private PagoRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("pagos_test")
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

        _repository = new PagoRepository(_context);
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
        return new Cliente
        {
            Usuario = CrearUsuarioValido("cliente.pago@reservas.local"),
            Nombre = "Cliente",
            Apellidos = "De Prueba",
            FechaNacimiento = new DateTime(
                1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
            Dni = "12345678Z",
            NumeroPermisoConducir = "X1234567",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActivo = true
        };
    }

    private static Reserva CrearReservaValida(long clienteId)
    {
        return new Reserva
        {
            CodigoRefencia = "ABC123",
            ClienteId = clienteId,
            Categoria = CategoriaEnum.Descapotable,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(
                2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
            FechaDevolucion = new DateTime(
                2026, 12, 12, 10, 0, 0, DateTimeKind.Utc),
            Estado = Estado.Confirmada,
            PrecioTotal = 105m,
            Notas = "Reserva para pruebas de integración"
        };
    }

    private static Pago CrearPagoValido(long reservaId)
    {
        return new Pago
        {
            ReservaId = reservaId,
            Importe = 105m,
            Divisa = "EUR",
            Estado = EstadoPago.Aprobado,
            MarcaTarjeta = MarcaTarjeta.Visa,
            Fecha = DateTime.UtcNow,
            UltimosCuatroDigitos = "1234",
            TarjetaCifrada = "tarjeta_cifrada_test",
            ReferenciaPasarela = "REF-TEST-001"
        };
    }

    private async Task<Reserva> CrearReservaConClienteValidoAsync()
    {
        var cliente = CrearClienteValido();

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        return reserva;
    }

    // =========================
    // GetReservaByIdAsync
    // =========================

    [Test]
    public async Task GetReservaByIdAsync_WhenReservaExists_ReturnsReserva()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        // Act
        var result = await _repository.GetReservaByIdAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(reserva.Id));
            Assert.That(result.CodigoRefencia, Is.EqualTo("ABC123"));
            Assert.That(result.ClienteId, Is.EqualTo(reserva.ClienteId));
        });
    }

    [Test]
    public async Task GetReservaByIdAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.GetReservaByIdAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // AddPagoAsync
    // =========================

    [Test]
    public async Task AddPagoAsync_WhenPagoIsValid_SavesPago()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();
        var pago = CrearPagoValido(reserva.Id);

        // Act
        await _repository.AddPagoAsync(pago);

        // Assert
        Assert.That(pago.Id, Is.GreaterThan(0));

        var saved = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.ReservaId, Is.EqualTo(reserva.Id));
            Assert.That(saved.Importe, Is.EqualTo(105m));
            Assert.That(saved.Divisa, Is.EqualTo("EUR"));
            Assert.That(saved.Estado, Is.EqualTo(EstadoPago.Aprobado));
            Assert.That(saved.MarcaTarjeta, Is.EqualTo(MarcaTarjeta.Visa));
            Assert.That(saved.UltimosCuatroDigitos, Is.EqualTo("1234"));
        });
    }

    [Test]
    public async Task AddPagoAsync_WhenPagoIsValid_PersistsPagoInDatabase()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();
        var pago = CrearPagoValido(reserva.Id);

        // Act
        await _repository.AddPagoAsync(pago);

        // Assert
        await using var verificationContext = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(_postgres.GetConnectionString())
                .Options);

        var saved = await verificationContext.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago.Id);

        Assert.That(saved, Is.Not.Null);
    }

    // =========================
    // DevolverPagoAsync
    // =========================

    [Test]
    public async Task DevolverPagoAsync_WhenPagoExists_ChangesEstadoToReembolsado()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();
        var pago = CrearPagoValido(reserva.Id);

        _context.Pagos.Add(pago);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DevolverPagoAsync(reserva.Id);

        // Assert
        var saved = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Estado, Is.EqualTo(EstadoPago.Reembolsado));
    }

    [Test]
    public async Task DevolverPagoAsync_WhenPagoDoesNotExist_DoesNotThrowException()
    {
        // Arrange
        const long reservaId = 999;

        // Act
        Assert.DoesNotThrowAsync(async () =>
            await _repository.DevolverPagoAsync(reservaId));

        // Assert
        Assert.That(await _context.Pagos.CountAsync(), Is.Zero);
    }

    [Test]
    public async Task DevolverPagoAsync_WhenPagoAlreadyReembolsado_KeepsEstadoReembolsado()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();
        var pago = CrearPagoValido(reserva.Id);

        pago.Estado = EstadoPago.Reembolsado;

        _context.Pagos.Add(pago);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DevolverPagoAsync(reserva.Id);

        // Assert
        var saved = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Estado, Is.EqualTo(EstadoPago.Reembolsado));
    }

    [Test]
    public async Task DevolverPagoAsync_WhenPagoExists_DoesNotModifyOtherPago()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        var otraReserva = CrearReservaValida(reserva.ClienteId);
        otraReserva.CodigoRefencia = "DEF456";

        _context.Reservas.Add(otraReserva);
        await _context.SaveChangesAsync();

        var pago1 = CrearPagoValido(reserva.Id);
        var pago2 = CrearPagoValido(otraReserva.Id);
        pago2.ReferenciaPasarela = "REF-TEST-002";

        _context.Pagos.AddRange(pago1, pago2);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DevolverPagoAsync(reserva.Id);

        // Assert
        var pagoNoModificado = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago2.Id);

        Assert.That(pagoNoModificado, Is.Not.Null);
        Assert.That(
            pagoNoModificado!.Estado,
            Is.EqualTo(EstadoPago.Aprobado));
    }
}