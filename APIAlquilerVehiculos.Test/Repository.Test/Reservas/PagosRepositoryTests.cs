
using System;
using System.Linq;
using System.Threading.Tasks;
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
            FechaNacimiento = new DateTime(1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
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
            FechaRecogida = new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
            FechaDevolucion = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc),
            Estado = Estado.Confirmada,
            PrecioTotal = 105m,
            Notas = "Reserva para pruebas de integración"
        };
    }

    private static Pago CrearPagoValido(
        long reservaId,
        string referencia = "REF-TEST-001",
        TipoOperacionPago tipoOperacion = TipoOperacionPago.PagoInicial,
        EstadoPago estado = EstadoPago.Completado)
    {
        return new Pago
        {
            ReservaId = reservaId,
            Importe = 105m,
            Divisa = "EUR",
            Estado = estado,
            TipoOperacion = tipoOperacion,
            MarcaTarjeta = MarcaTarjeta.Visa,
            Fecha = DateTime.UtcNow,
            UltimosCuatroDigitos = "1234",
            TarjetaCifrada = "tarjeta_cifrada_test",
            ReferenciaPasarela = referencia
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

    private async Task<Pago> CrearPagoEnBaseDeDatosAsync(
        long reservaId,
        string referencia = "REF-TEST-001",
        TipoOperacionPago tipoOperacion = TipoOperacionPago.PagoInicial,
        EstadoPago estado = EstadoPago.Completado)
    {
        var pago = CrearPagoValido(reservaId, referencia, tipoOperacion, estado);

        _context.Pagos.Add(pago);
        await _context.SaveChangesAsync();

        return pago;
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
    // GetPagosByReservaAsync
    // =========================

    [Test]
    public async Task GetPagosByReservaAsync_WhenPagosExist_ReturnsAllPagos()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        var pago1 = CrearPagoValido(
            reserva.Id,
            "REF-TEST-001",
            TipoOperacionPago.PagoInicial);

        var pago2 = CrearPagoValido(
            reserva.Id,
            "REF-TEST-002",
            TipoOperacionPago.PagoAdicional);

        _context.Pagos.AddRange(pago1, pago2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPagosByReservaAsync(reserva.Id);

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(result[0].Id, Is.EqualTo(pago1.Id));
            Assert.That(result[1].Id, Is.EqualTo(pago2.Id));
            Assert.That(result.All(p => p.ReservaId == reserva.Id), Is.True);
        });
    }

    [Test]
    public async Task GetPagosByReservaAsync_WhenNoPagosExist_ReturnsEmptyList()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        // Act
        var result = await _repository.GetPagosByReservaAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Empty);
    }

    // =========================
    // GetPagoByIdAsync
    // =========================

    [Test]
    public async Task GetPagoByIdAsync_WhenPagoExists_ReturnsPago()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();
        var pago = await CrearPagoEnBaseDeDatosAsync(reserva.Id);

        // Act
        var result = await _repository.GetPagoByIdAsync(pago.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(pago.Id));
            Assert.That(result.ReservaId, Is.EqualTo(reserva.Id));
            Assert.That(result.Importe, Is.EqualTo(105m));
            Assert.That(result.Estado, Is.EqualTo(EstadoPago.Completado));
        });
    }

    [Test]
    public async Task GetPagoByIdAsync_WhenPagoDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.GetPagoByIdAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // GetPagoPendienteByReservaAsync
    // =========================

    [Test]
    public async Task GetPagoPendienteByReservaAsync_WhenPagoPendienteExists_ReturnsPago()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        var pago = await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.GetPagoPendienteByReservaAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(pago.Id));
            Assert.That(result.Estado, Is.EqualTo(EstadoPago.Pendiente));
        });
    }

    [Test]
    public async Task GetPagoPendienteByReservaAsync_WhenNoPagoPendienteExists_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            estado: EstadoPago.Completado);

        // Act
        var result = await _repository.GetPagoPendienteByReservaAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // TienePagosPendientesAsync
    // =========================

    [Test]
    public async Task TienePagosPendientesAsync_WhenPendingPaymentsExist_ReturnsTrue()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.TienePagosPendientesAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task TienePagosPendientesAsync_WhenNoPendingPaymentsExist_ReturnsFalse()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            estado: EstadoPago.Completado);

        // Act
        var result = await _repository.TienePagosPendientesAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.False);
    }

    // =========================
    // AddPagoAsync
    // =========================

    [Test]
    public async Task AddPagoAsync_WhenPagoIsValid_AddsPagoToContext()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();
        var pago = CrearPagoValido(reserva.Id);

        // Act
        await _repository.AddPagoAsync(pago);

        // Assert
        Assert.That(_context.Entry(pago).State, Is.EqualTo(EntityState.Added));

        await _context.SaveChangesAsync();

        var saved = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.ReservaId, Is.EqualTo(reserva.Id));
            Assert.That(saved.Importe, Is.EqualTo(105m));
            Assert.That(saved.Divisa, Is.EqualTo("EUR"));
            Assert.That(saved.Estado, Is.EqualTo(EstadoPago.Completado));
            Assert.That(saved.TipoOperacion, Is.EqualTo(TipoOperacionPago.PagoInicial));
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
        await _context.SaveChangesAsync();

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
    // UpdateEstadoPagoAsync
    // =========================

    [Test]
    public async Task UpdateEstadoPagoAsync_WhenPagoExists_UpdatesEstado()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        var pago = await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            estado: EstadoPago.Pendiente);

        // Act
        await _repository.UpdateEstadoPagoAsync(pago.Id, EstadoPago.Completado);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pago.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Estado, Is.EqualTo(EstadoPago.Completado));
    }

    [Test]
    public async Task UpdateEstadoPagoAsync_WhenPagoDoesNotExist_DoesNotThrowException()
    {
        // Arrange
        const long pagoId = 999;

        // Act
        Assert.DoesNotThrowAsync(async () =>
            await _repository.UpdateEstadoPagoAsync(pagoId, EstadoPago.Completado));

        // Assert
        Assert.That(await _context.Pagos.CountAsync(), Is.Zero);
    }

    // =========================
    // GetPagoInicialPendienteAsync
    // =========================

    [Test]
    public async Task GetPagoInicialPendienteAsync_WhenInitialPaymentIsPending_ReturnsPago()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        var pago = await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            tipoOperacion: TipoOperacionPago.PagoInicial,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.GetPagoInicialPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(pago.Id));
            Assert.That(result.TipoOperacion, Is.EqualTo(TipoOperacionPago.PagoInicial));
            Assert.That(result.Estado, Is.EqualTo(EstadoPago.Pendiente));
        });
    }

    [Test]
    public async Task GetPagoInicialPendienteAsync_WhenInitialPaymentIsCompleted_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            tipoOperacion: TipoOperacionPago.PagoInicial,
            estado: EstadoPago.Completado);

        // Act
        var result = await _repository.GetPagoInicialPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetPagoInicialPendienteAsync_WhenOnlyAdditionalPaymentIsPending_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            tipoOperacion: TipoOperacionPago.PagoAdicional,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.GetPagoInicialPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetPagoInicialPendienteAsync_WhenNoPaymentsExist_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        // Act
        var result = await _repository.GetPagoInicialPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // GetPagoTardioPendienteAsync
    // =========================

    [Test]
    public async Task GetPagoTardioPendienteAsync_WhenLatePaymentIsPending_ReturnsPago()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        var pago = await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            referencia: "REF-LATE-001",
            tipoOperacion: TipoOperacionPago.PagoTardio,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.GetPagoTardioPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(pago.Id));
            Assert.That(result.ReservaId, Is.EqualTo(reserva.Id));
            Assert.That(result.TipoOperacion, Is.EqualTo(TipoOperacionPago.PagoTardio));
            Assert.That(result.Estado, Is.EqualTo(EstadoPago.Pendiente));
            Assert.That(result.Importe, Is.EqualTo(105m));
        });
    }

    [Test]
    public async Task GetPagoTardioPendienteAsync_WhenLatePaymentIsCompleted_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            referencia: "REF-LATE-002",
            tipoOperacion: TipoOperacionPago.PagoTardio,
            estado: EstadoPago.Completado);

        // Act
        var result = await _repository.GetPagoTardioPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetPagoTardioPendienteAsync_WhenOnlyAdditionalPaymentIsPending_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            referencia: "REF-ADD-001",
            tipoOperacion: TipoOperacionPago.PagoAdicional,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.GetPagoTardioPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetPagoTardioPendienteAsync_WhenNoPaymentsExist_ReturnsNull()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        // Act
        var result = await _repository.GetPagoTardioPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetPagoTardioPendienteAsync_WhenMultiplePendingPaymentsExist_ReturnsLatePayment()
    {
        // Arrange
        var reserva = await CrearReservaConClienteValidoAsync();

        await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            referencia: "REF-ADD-002",
            tipoOperacion: TipoOperacionPago.PagoAdicional,
            estado: EstadoPago.Pendiente);

        var pagoTardio = await CrearPagoEnBaseDeDatosAsync(
            reserva.Id,
            referencia: "REF-LATE-003",
            tipoOperacion: TipoOperacionPago.PagoTardio,
            estado: EstadoPago.Pendiente);

        // Act
        var result = await _repository.GetPagoTardioPendienteAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(pagoTardio.Id));
            Assert.That(result.TipoOperacion, Is.EqualTo(TipoOperacionPago.PagoTardio));
            Assert.That(result.Estado, Is.EqualTo(EstadoPago.Pendiente));
        });
    }
}
