using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Pagos;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories.Pagos;
using APIAlquilerVehiculos.Services.Pagos;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Pagos;

/// <summary>
/// Tests unitarios de <see cref="PagoService"/>.
/// Se simulan con Moq el repositorio, la pasarela de pago, el cifrador y la unidad de trabajo,
/// para comprobar todos los caminos del patrón Result (éxito y cada error de negocio)
/// y la gestión de la transacción (commit / rollback).
/// </summary>
[TestFixture]
public class PagoServiceTests
{
    private const long ReservaId = 10;

    private Mock<IPagoRepository> _repositoryMock = null!;
    private Mock<IPasarelaPago> _pasarelaMock = null!;
    private Mock<ICifradorTarjeta> _cifradorMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private PagoService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IPagoRepository>();
        _pasarelaMock = new Mock<IPasarelaPago>();
        _cifradorMock = new Mock<ICifradorTarjeta>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _cifradorMock.Setup(c => c.Cifrar(It.IsAny<string>())).Returns("CIFRADO");

        _service = new PagoService(
            _repositoryMock.Object,
            _pasarelaMock.Object,
            _cifradorMock.Object,
            _unitOfWorkMock.Object);
    }

    // =========================
    // CrearPagoAsync
    // =========================

    [TestCase(0)]
    [TestCase(-5)]
    public async Task CrearPagoAsync_WhenImporteIsNotPositive_ReturnsBusinessRuleError(decimal importe)
    {
        // Act
        var result = await _service.CrearPagoAsync(ReservaId, importe, TipoOperacionPago.PagoInicial);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<BusinessRuleError>());
    }

    [Test]
    public async Task CrearPagoAsync_WhenTipoOperacionIsNotDefined_ReturnsBusinessRuleError()
    {
        // Act: (TipoOperacionPago)99 no existe en el enum → Enum.IsDefined devuelve false
        var result = await _service.CrearPagoAsync(ReservaId, 50m, (TipoOperacionPago)99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("tipo de operación"));
    }

    [Test]
    public async Task CrearPagoAsync_WhenReservaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetReservaByIdAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.CrearPagoAsync(ReservaId, 50m, TipoOperacionPago.PagoInicial);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
    }

    [Test]
    public async Task CrearPagoAsync_WhenPagoInicialAlreadyPending_UpdatesExistingPago()
    {
        // Arrange: ya hay un pago inicial pendiente → en lugar de crear otro, se actualiza su importe
        ConfigurarReservaExistente();

        var pendiente = CrearPago(1, 80m, EstadoPago.Pendiente, TipoOperacionPago.PagoInicial);
        _repositoryMock
            .Setup(r => r.GetPagoInicialPendienteAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendiente);

        // Act
        var result = await _service.CrearPagoAsync(ReservaId, 120m, TipoOperacionPago.PagoInicial);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(1));
        Assert.That(result.Value.Importe, Is.EqualTo(120m));

        _repositoryMock.Verify(r => r.AddPagoAsync(It.IsAny<Pago>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CrearPagoAsync_WhenPagoInicialAndNoPending_CreatesPendingPago()
    {
        // Arrange
        ConfigurarReservaExistente();

        _repositoryMock
            .Setup(r => r.GetPagoInicialPendienteAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pago?)null);

        // Act
        var result = await _service.CrearPagoAsync(ReservaId, 150m, TipoOperacionPago.PagoInicial);

        // Assert: el nuevo pago nace "Pendiente" (aún no se ha cobrado)
        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Estado, Is.EqualTo(EstadoPago.Pendiente));
            Assert.That(result.Value.Importe, Is.EqualTo(150m));
            Assert.That(result.Value.Divisa, Is.EqualTo("EUR"));
        });

        _repositoryMock.Verify(r => r.AddPagoAsync(
                It.Is<Pago>(p => p.ReservaId == ReservaId && p.TipoOperacion == TipoOperacionPago.PagoInicial),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // Las devoluciones se registran directamente como "Reembolsado"
    [TestCase(TipoOperacionPago.DevolucionParcial)]
    [TestCase(TipoOperacionPago.DevolucionTotal)]
    public async Task CrearPagoAsync_WhenDevolucion_CreatesReembolsadoPago(TipoOperacionPago tipo)
    {
        // Arrange
        ConfigurarReservaExistente();

        // Act
        var result = await _service.CrearPagoAsync(ReservaId, 30m, tipo);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Estado, Is.EqualTo(EstadoPago.Reembolsado));

        // Para una devolución no se busca ningún pago inicial pendiente
        _repositoryMock.Verify(
            r => r.GetPagoInicialPendienteAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task CrearPagoAsync_WhenPagoAdicional_CreatesPendingPago()
    {
        // Arrange
        ConfigurarReservaExistente();

        // Act
        var result = await _service.CrearPagoAsync(ReservaId, 25m, TipoOperacionPago.PagoAdicional);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Estado, Is.EqualTo(EstadoPago.Pendiente));
        Assert.That(result.Value.TipoOperacion, Is.EqualTo(TipoOperacionPago.PagoAdicional));
    }

    // =========================
    // CrearOActualizarPagoTardioAsync
    // =========================

    [Test]
    public async Task CrearOActualizarPagoTardioAsync_WhenImporteIsNotPositive_ReturnsBusinessRuleError()
    {
        // Act
        var result = await _service.CrearOActualizarPagoTardioAsync(ReservaId, 0m);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<BusinessRuleError>());
    }

    [Test]
    public async Task CrearOActualizarPagoTardioAsync_WhenPendingPagoTardioExists_AddsImporte()
    {
        // Arrange: ya existe un recargo por retraso de 20 € → se suman otros 15 €
        var pendiente = CrearPago(3, 20m, EstadoPago.Pendiente, TipoOperacionPago.PagoTardio);
        _repositoryMock
            .Setup(r => r.GetPagoTardioPendienteAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pendiente);

        // Act
        var result = await _service.CrearOActualizarPagoTardioAsync(ReservaId, 15m);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Importe, Is.EqualTo(35m));
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CrearOActualizarPagoTardioAsync_WhenNoPendingPagoTardio_CreatesNewOne()
    {
        // Arrange
        ConfigurarReservaExistente();
        _repositoryMock
            .Setup(r => r.GetPagoTardioPendienteAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pago?)null);

        // Act
        var result = await _service.CrearOActualizarPagoTardioAsync(ReservaId, 15m);

        // Assert: delega en CrearPagoAsync con tipo PagoTardio
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.TipoOperacion, Is.EqualTo(TipoOperacionPago.PagoTardio));
        _repositoryMock.Verify(r => r.AddPagoAsync(It.IsAny<Pago>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // =========================
    // ProcesarPagoAsync
    // =========================

    [Test]
    public async Task ProcesarPagoAsync_WhenReservaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetReservaByIdAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.ProcesarPagoAsync(ReservaId, Tarjeta("4111111111111111"));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenNoPendingPagos_ReturnsBusinessRuleError()
    {
        // Arrange: solo hay pagos ya completados o devoluciones → nada que cobrar
        ConfigurarReservaExistente();
        ConfigurarPagos(
            CrearPago(1, 50m, EstadoPago.Completado, TipoOperacionPago.PagoInicial),
            CrearPago(2, 10m, EstadoPago.Fallido, TipoOperacionPago.DevolucionTotal));

        // Act
        var result = await _service.ProcesarPagoAsync(ReservaId, Tarjeta("4111111111111111"));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("no tiene pagos pendientes"));
        _unitOfWorkMock.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // Prueba la detección de marca de tarjeta por su primer/segundos dígitos (método privado ObtenerMarca)
    [TestCase("4111111111111111", MarcaTarjeta.Visa)]
    [TestCase("5105105105105100", MarcaTarjeta.Mastercard)]
    [TestCase("5200828282828210", MarcaTarjeta.Mastercard)]
    [TestCase("5300000000000006", MarcaTarjeta.Mastercard)]
    [TestCase("5400000000000005", MarcaTarjeta.Mastercard)]
    [TestCase("5555555555554444", MarcaTarjeta.Mastercard)]
    [TestCase("378282246310005", MarcaTarjeta.Otra)]
    public async Task ProcesarPagoAsync_WhenPasarelaApproves_CompletesPagosAndCommits(
        string numero, MarcaTarjeta marcaEsperada)
    {
        // Arrange: un pago pendiente y otro fallido de tipo PagoAdicional (ambos se reintentan)
        ConfigurarReservaExistente();

        var pendiente = CrearPago(1, 100m, EstadoPago.Pendiente, TipoOperacionPago.PagoInicial);
        var fallido = CrearPago(2, 20m, EstadoPago.Fallido, TipoOperacionPago.PagoAdicional);
        ConfigurarPagos(pendiente, fallido);
        ConfigurarGetPagoById(pendiente, fallido);

        _pasarelaMock
            .Setup(p => p.ProcesarPagoAsync(numero, 120m, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResultadoPasarela { Aprobado = true, Referencia = "REF-1" });

        // Act
        var result = await _service.ProcesarPagoAsync(ReservaId, Tarjeta(numero));

        // Assert: se cobra la suma (120 €) y se devuelve el último pago procesado
        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(2));
            Assert.That(result.Value.Estado, Is.EqualTo(EstadoPago.Completado));
            Assert.That(result.Value.MarcaTarjeta, Is.EqualTo(marcaEsperada));
            Assert.That(result.Value.UltimosCuatroDigitos, Is.EqualTo(numero[^4..]));
            Assert.That(pendiente.TarjetaCifrada, Is.EqualTo("CIFRADO"));
            Assert.That(pendiente.ReferenciaPasarela, Is.EqualTo("REF-1"));
        });

        _unitOfWorkMock.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenPasarelaRejects_MarksPagosAsFallido()
    {
        // Arrange
        ConfigurarReservaExistente();

        // Un pago inicial que ya falló una vez también se reintenta
        var pendiente = CrearPago(1, 100m, EstadoPago.Fallido, TipoOperacionPago.PagoInicial);
        ConfigurarPagos(pendiente);
        ConfigurarGetPagoById(pendiente);

        _pasarelaMock
            .Setup(p => p.ProcesarPagoAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResultadoPasarela { Aprobado = false, Referencia = "REF-KO" });

        // Act
        var result = await _service.ProcesarPagoAsync(ReservaId, Tarjeta("4111111111111111"));

        // Assert: la operación termina bien (Success) pero el pago queda "Fallido"
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Estado, Is.EqualTo(EstadoPago.Fallido));
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenPagoDisappearsDuringProcess_SkipsIt()
    {
        // Arrange: el pago 1 aparece en el listado, pero al recargarlo ya no existe (continue del foreach)
        ConfigurarReservaExistente();

        var desaparecido = CrearPago(1, 50m, EstadoPago.Pendiente, TipoOperacionPago.PagoInicial);
        var existente = CrearPago(2, 50m, EstadoPago.Pendiente, TipoOperacionPago.PagoAdicional);
        ConfigurarPagos(desaparecido, existente);
        ConfigurarGetPagoById(existente);

        _pasarelaMock
            .Setup(p => p.ProcesarPagoAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ResultadoPasarela { Aprobado = true, Referencia = "REF-2" });

        // Act
        var result = await _service.ProcesarPagoAsync(ReservaId, Tarjeta("4111111111111111"));

        // Assert: solo se cifra la tarjeta para el pago que sí existe
        Assert.That(result.IsSuccess, Is.True);
        _cifradorMock.Verify(c => c.Cifrar(It.IsAny<string>()), Times.Once);
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenPasarelaThrows_RollsBackAndReturnsInternalError()
    {
        // Arrange
        ConfigurarReservaExistente();
        ConfigurarPagos(CrearPago(1, 100m, EstadoPago.Pendiente, TipoOperacionPago.PagoInicial));

        _pasarelaMock
            .Setup(p => p.ProcesarPagoAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Pasarela caída"));

        // Act
        var result = await _service.ProcesarPagoAsync(ReservaId, Tarjeta("4111111111111111"));

        // Assert: cualquier excepción dentro de la transacción → rollback + InternalError
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<InternalError>());

        _unitOfWorkMock.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // =========================
    // Helpers
    // =========================

    private static ProcesarPagoRequestDto Tarjeta(string numero) => new() { NumeroTarjeta = numero };

    private static Pago CrearPago(long id, decimal importe, EstadoPago estado, TipoOperacionPago tipo) => new()
    {
        Id = id,
        ReservaId = ReservaId,
        Importe = importe,
        Estado = estado,
        TipoOperacion = tipo,
        Fecha = DateTime.UtcNow
    };

    private void ConfigurarReservaExistente()
    {
        _repositoryMock
            .Setup(r => r.GetReservaByIdAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Reserva { Id = ReservaId, CodigoRefencia = "PAGO01" });
    }

    private void ConfigurarPagos(params Pago[] pagos)
    {
        _repositoryMock
            .Setup(r => r.GetPagosByReservaAsync(ReservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagos.ToList());
    }

    private void ConfigurarGetPagoById(params Pago[] pagos)
    {
        foreach (var pago in pagos)
        {
            _repositoryMock
                .Setup(r => r.GetPagoByIdAsync(pago.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(pago);
        }
    }
}
