
using System;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Errors.Pagos;
using APIAlquilerVehiculos.Models.Pagos;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories.Pagos;
using APIAlquilerVehiculos.Services.Pagos;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Tests.Services.Pagos;

[TestFixture]
public class PagoServiceTests
{
    private Mock<IPagoRepository> _repository = null!;
    private Mock<IPasarelaPago> _pasarela = null!;
    private Mock<ICifradorTarjeta> _cifrador = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;

    private PagoService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<IPagoRepository>();
        _pasarela = new Mock<IPasarelaPago>();
        _cifrador = new Mock<ICifradorTarjeta>();
        _unitOfWork = new Mock<IUnitOfWork>();

        _service = new PagoService(
            _repository.Object,
            _pasarela.Object,
            _cifrador.Object,
            _unitOfWork.Object);
    }

    // =====================================================
    // CREAR PAGO
    // =====================================================

    [Test]
    public async Task CrearPagoAsync_ImporteInvalido_DebeRetornarError()
    {
        // Act
        var result = await _service.CrearPagoAsync(
            1, 0, TipoOperacionPago.PagoInicial);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(PagoErrors.ImporteInvalido()));
    }

    [Test]
    public async Task CrearPagoAsync_TipoOperacionInvalido_DebeRetornarError()
    {
        // Act
        var result = await _service.CrearPagoAsync(
            1, 100, (TipoOperacionPago)999);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(PagoErrors.TipoOperacionInvalido()));
    }

    [Test]
    public async Task CrearPagoAsync_ReservaInexistente_DebeRetornarError()
    {
        // Arrange
        _repository
            .Setup(x => x.GetReservaByIdAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.CrearPagoAsync(
            1, 100, TipoOperacionPago.PagoInicial);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(PagoErrors.ReservaNotFound(1)));
    }

    [Test]
    public async Task CrearPagoAsync_PagoInicialPendiente_DebeActualizarImporte()
    {
        // Arrange
        var pago = new Pago
        {
            Id = 1,
            ReservaId = 1,
            Importe = 100,
            Divisa = "EUR",
            Estado = EstadoPago.Pendiente,
            TipoOperacion = TipoOperacionPago.PagoInicial,
            Fecha = DateTime.UtcNow
        };

        _repository
            .Setup(x => x.GetReservaByIdAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Reserva());

        _repository
            .Setup(x => x.GetPagoInicialPendienteAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pago);

        // Act
        var result = await _service.CrearPagoAsync(
            1, 150, TipoOperacionPago.PagoInicial);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(pago.Importe, Is.EqualTo(150));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task CrearPagoAsync_PagoAdicional_DebeCrearPago()
    {
        // Arrange
        _repository
            .Setup(x => x.GetReservaByIdAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Reserva());

        Pago? pagoGuardado = null;

        _repository
            .Setup(x => x.AddPagoAsync(
                It.IsAny<Pago>(),
                It.IsAny<CancellationToken>()))
            .Callback<Pago, CancellationToken>((p, _) => pagoGuardado = p)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.CrearPagoAsync(
            1, 200, TipoOperacionPago.PagoAdicional);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(pagoGuardado, Is.Not.Null);
        Assert.That(pagoGuardado!.Importe, Is.EqualTo(200));
        Assert.That(pagoGuardado.Divisa, Is.EqualTo("EUR"));
        Assert.That(pagoGuardado.Estado, Is.EqualTo(EstadoPago.Pendiente));
        Assert.That(pagoGuardado.TipoOperacion,
            Is.EqualTo(TipoOperacionPago.PagoAdicional));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =====================================================
    // CREAR O ACTUALIZAR PAGO TARDÍO
    // =====================================================

    [Test]
    public async Task CrearOActualizarPagoTardioAsync_ImporteInvalido_DebeRetornarError()
    {
        // Act
        var result = await _service.CrearOActualizarPagoTardioAsync(1, 0);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(PagoErrors.ImporteInvalido()));
    }

    [Test]
    public async Task CrearOActualizarPagoTardioAsync_ExistePagoPendiente_DebeActualizarImporte()
    {
        // Arrange
        var pago = new Pago
        {
            Id = 1,
            ReservaId = 1,
            Importe = 100,
            Divisa = "EUR",
            Estado = EstadoPago.Pendiente,
            TipoOperacion = TipoOperacionPago.PagoTardio,
            Fecha = DateTime.UtcNow
        };

        _repository
            .Setup(x => x.GetPagoTardioPendienteAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pago);

        // Act
        var result = await _service.CrearOActualizarPagoTardioAsync(1, 50);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(pago.Importe, Is.EqualTo(150));

        _unitOfWork.Verify(
            x => x.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =====================================================
    // PROCESAR PAGO
    // =====================================================

    [Test]
    public async Task ProcesarPagoAsync_ReservaInexistente_DebeRetornarError()
    {
        // Arrange
        _repository
            .Setup(x => x.GetReservaByIdAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        var request = new ProcesarPagoRequestDto();

        // Act
        var result = await _service.ProcesarPagoAsync(1, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(PagoErrors.ReservaNotFound(1)));
    }

    [Test]
    public async Task ProcesarPagoAsync_SinPagosPendientes_DebeRetornarError()
    {
        // Arrange
        _repository
            .Setup(x => x.GetReservaByIdAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Reserva());

        _repository
            .Setup(x => x.GetPagosByReservaAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var request = new ProcesarPagoRequestDto();

        // Act
        var result = await _service.ProcesarPagoAsync(1, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(PagoErrors.NoHayPagosPendientes()));

        _pasarela.Verify(
            x => x.ProcesarPagoAsync(
                It.IsAny<string>(),
                It.IsAny<decimal>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
