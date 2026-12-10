using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories.Pagos;
using APIAlquilerVehiculos.Services.Pagos;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Configuration;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Pagos;

/// <summary>
/// Tests de <see cref="PagoCoordinador"/>: procesa el pago y, si es el pago inicial completado,
/// confirma la reserva.
/// </summary>
[TestFixture]
public class PagoCoordinadorTests
{
    private Mock<IPagoService> _pagoServiceMock = null!;
    private Mock<IReservaService> _reservaServiceMock = null!;
    private PagoCoordinador _coordinador = null!;

    private readonly ProcesarPagoRequestDto _request = new() { NumeroTarjeta = "4111111111111111" };

    [SetUp]
    public void SetUp()
    {
        _pagoServiceMock = new Mock<IPagoService>();
        _reservaServiceMock = new Mock<IReservaService>();
        _coordinador = new PagoCoordinador(_pagoServiceMock.Object, _reservaServiceMock.Object);
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenPagoFails_ReturnsErrorWithoutTouchingReserva()
    {
        // Arrange
        _pagoServiceMock
            .Setup(p => p.ProcesarPagoAsync(1, _request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<PagoResponseDto, DomainError>(new BusinessRuleError("sin pagos")));

        // Act
        var result = await _coordinador.ProcesarPagoAsync(1, _request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        _reservaServiceMock.Verify(VerifyUpdateStatus(), Times.Never);
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenPagoInicialCompletado_ConfirmsReserva()
    {
        // Arrange
        ConfigurarPago(TipoOperacionPago.PagoInicial, EstadoPago.Completado);

        _reservaServiceMock
            .Setup(VerifyUpdateStatus())
            .ReturnsAsync(Result.Success<ReservaDto, DomainError>(CrearReservaDto()));

        // Act
        var result = await _coordinador.ProcesarPagoAsync(1, _request);

        // Assert: se llama a UpdateStatusAsync con Estado.Confirmada y esInterno = true
        Assert.That(result.IsSuccess, Is.True);
        _reservaServiceMock.Verify(r => r.UpdateStatusAsync(
                5L,
                It.Is<ReservaUpdateStatusRequestDto>(d => d.Estado == Estado.Confirmada),
                It.IsAny<CancellationToken>(),
                true),
            Times.Once);
    }

    [Test]
    public async Task ProcesarPagoAsync_WhenConfirmarReservaFails_ReturnsThatError()
    {
        // Arrange
        ConfigurarPago(TipoOperacionPago.PagoInicial, EstadoPago.Completado);

        var error = NotFoundError.FromResource("Reserva", "5");
        _reservaServiceMock
            .Setup(VerifyUpdateStatus())
            .ReturnsAsync(Result.Failure<ReservaDto, DomainError>(error));

        // Act
        var result = await _coordinador.ProcesarPagoAsync(1, _request);

        // Assert: el error de la reserva se propaga al llamante
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(error));
    }

    // Cualquier combinación que NO sea "PagoInicial + Completado" no confirma la reserva
    [TestCase(TipoOperacionPago.PagoInicial, EstadoPago.Fallido)]
    [TestCase(TipoOperacionPago.PagoAdicional, EstadoPago.Completado)]
    public async Task ProcesarPagoAsync_WhenNotInitialCompletedPago_DoesNotConfirmReserva(
        TipoOperacionPago tipo, EstadoPago estado)
    {
        // Arrange
        ConfigurarPago(tipo, estado);

        // Act
        var result = await _coordinador.ProcesarPagoAsync(1, _request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _reservaServiceMock.Verify(VerifyUpdateStatus(), Times.Never);
    }

    private void ConfigurarPago(TipoOperacionPago tipo, EstadoPago estado)
    {
        _pagoServiceMock
            .Setup(p => p.ProcesarPagoAsync(1, _request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<PagoResponseDto, DomainError>(new PagoResponseDto
            {
                Id = 9,
                ReservaId = 5,
                TipoOperacion = tipo,
                Estado = estado
            }));
    }

    private static System.Linq.Expressions.Expression<Func<IReservaService, Task<Result<ReservaDto, DomainError>>>>
        VerifyUpdateStatus() =>
        r => r.UpdateStatusAsync(
            It.IsAny<long>(),
            It.IsAny<ReservaUpdateStatusRequestDto>(),
            It.IsAny<CancellationToken>(),
            It.IsAny<bool>());

    private static ReservaDto CrearReservaDto() => new(
        5, "RES005", 1, null, CategoriaEnum.Coupe, "vehiculo01",
        DateTime.UtcNow, DateTime.UtcNow, DateTime.UtcNow.AddDays(2), 2,
        Estado.Confirmada, [], [], 100m, null, 0);
}

/// <summary>
/// Tests de <see cref="ReservaEstadoUpdater"/>: confirma una reserva sin pasar por el servicio de reservas.
/// </summary>
[TestFixture]
public class ReservaEstadoUpdaterTests
{
    private Mock<IPagoRepository> _pagoRepositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;
    private ReservaEstadoUpdater _updater = null!;

    [SetUp]
    public void SetUp()
    {
        _pagoRepositoryMock = new Mock<IPagoRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _updater = new ReservaEstadoUpdater(
            _pagoRepositoryMock.Object,
            new Mock<IReservaRepository>().Object,
            _unitOfWorkMock.Object);
    }

    [Test]
    public async Task ConfirmarReservaAsync_WhenReservaExists_SetsConfirmadaAndSaves()
    {
        // Arrange
        var reserva = new Reserva { Id = 1, CodigoRefencia = "R1", Estado = Estado.Pendiente };
        _pagoRepositoryMock
            .Setup(r => r.GetReservaByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _updater.ConfirmarReservaAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(reserva.Estado, Is.EqualTo(Estado.Confirmada));
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ConfirmarReservaAsync_WhenReservaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _pagoRepositoryMock
            .Setup(r => r.GetReservaByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _updater.ConfirmarReservaAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}

/// <summary>
/// Tests de <see cref="CifradorTarjeta"/> (AES-GCM) y de <see cref="PasarelaPagoSimulada"/>.
/// </summary>
[TestFixture]
public class CifradorYPasarelaTests
{
    /// <summary>Crea una configuración en memoria con la clave indicada (o sin clave si es null).</summary>
    private static IConfiguration Config(string? claveBase64) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Cifrado:Clave"] = claveBase64 })
            .Build();

    // Clave de PRUEBA de 32 bytes (AES-256) generada en el propio test; no es ningún secreto real
    private static string ClaveValida() => Convert.ToBase64String(new byte[32]);

    [Test]
    public void Constructor_WhenClaveIsMissing_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => _ = new CifradorTarjeta(Config(null)));
    }

    [Test]
    public void Cifrar_WhenClaveHasWrongLength_ThrowsInvalidOperationException()
    {
        // Arrange: 16 bytes (AES-128) → el cifrador exige 32
        var cifrador = new CifradorTarjeta(Config(Convert.ToBase64String(new byte[16])));

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() => cifrador.Cifrar("4111111111111111"));
    }

    [Test]
    public void Cifrar_WhenClaveIsValid_ReturnsNonceTagAndCipherText()
    {
        // Arrange
        var cifrador = new CifradorTarjeta(Config(ClaveValida()));
        const string tarjeta = "4111111111111111";

        // Act
        var cifrado1 = cifrador.Cifrar(tarjeta);
        var cifrado2 = cifrador.Cifrar(tarjeta);

        // Assert: 12 (nonce) + 16 (tag) + 16 (texto) bytes; y el nonce aleatorio hace que cada cifrado sea distinto
        var bytes = Convert.FromBase64String(cifrado1);
        Assert.Multiple(() =>
        {
            Assert.That(bytes, Has.Length.EqualTo(12 + 16 + tarjeta.Length));
            Assert.That(cifrado1, Does.Not.Contain(tarjeta));
            Assert.That(cifrado1, Is.Not.EqualTo(cifrado2));
        });
    }

    [Test]
    public async Task PasarelaPagoSimulada_ReturnsResultWithReference()
    {
        // Arrange
        var pasarela = new PasarelaPagoSimulada();

        // Act: el resultado (aprobado o no) es aleatorio, así que solo comprobamos la referencia
        var resultado = await pasarela.ProcesarPagoAsync("4111111111111111", 100m);

        // Assert: Guid en formato "N" → 32 caracteres hexadecimales sin guiones
        Assert.That(resultado.Referencia, Has.Length.EqualTo(32));
        Assert.That(resultado.Referencia, Does.Not.Contain("-"));
    }
}
