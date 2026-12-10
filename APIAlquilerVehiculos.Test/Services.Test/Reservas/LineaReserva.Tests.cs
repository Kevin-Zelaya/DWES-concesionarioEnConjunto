using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Errors.Common;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;

[TestFixture]
public class LineaReservaServiceTests
{
    private Mock<ILineaReservaRepository> _repositoryMock = null!;
    private Mock<ILogger<LineaReservaService>> _loggerMock = null!;
    private LineaReservaService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<ILineaReservaRepository>();
        _loggerMock = new Mock<ILogger<LineaReservaService>>();

        _service = new LineaReservaService(
            _repositoryMock.Object,
            _loggerMock.Object);
    }


    [Test]
    public async Task CreateLineasReservaAsync_WhenNoExistingLines_CreatesNewLines()
    {
        // Arrange
        var lineas = new List<LineaReserva>
        {
            CrearLineaValida()
        };

        _repositoryMock
            .Setup(r => r.GetByReservaIdAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LineaReserva>());

        _repositoryMock
            .Setup(r => r.CreateRangeAsync(
                It.IsAny<List<LineaReserva>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<LineaReserva> nuevas, CancellationToken _) => nuevas);

        // Act
        var result = await _service.CreateLineasReservaAsync(lineas, 2);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value[0].Concepto, Is.EqualTo(lineas[0].Concepto));
            Assert.That(result.Value[0].Cantidad, Is.EqualTo(2));
        });

        _repositoryMock.Verify(r => r.GetByReservaIdAsync(
            1,
            It.IsAny<CancellationToken>()), Times.Once);

        _repositoryMock.Verify(r => r.CreateRangeAsync(
            It.IsAny<List<LineaReserva>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateLineasReservaAsync_WhenEquivalentLineExists_IncreasesQuantity()
    {
        // Arrange
        var existente = CrearLineaValida();
        existente.Cantidad = 1;

        var nueva = CrearLineaValida();
        nueva.Cantidad = 2;

        _repositoryMock
            .Setup(r => r.GetByReservaIdAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LineaReserva> { existente });

        _repositoryMock
            .Setup(r => r.CreateRangeAsync(
                It.IsAny<List<LineaReserva>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<LineaReserva> nuevas, CancellationToken _) => nuevas);

        // Act
        var result = await _service.CreateLineasReservaAsync(
            new List<LineaReserva> { nueva }, 2);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(existente.Cantidad, Is.EqualTo(3));

        Assert.That(result.Value, Is.Empty);

        _repositoryMock.Verify(r => r.CreateRangeAsync(
            It.IsAny<List<LineaReserva>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateLineasReservaAsync_WhenLinesHaveDifferentCharacteristics_CreatesBoth()
    {
        // Arrange
        var existentes = new List<LineaReserva>
        {
            CrearLineaValida()
        };

        var nueva = CrearLineaValida();
        nueva.Concepto = "Silla infantil";

        _repositoryMock
            .Setup(r => r.GetByReservaIdAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existentes);

        _repositoryMock
            .Setup(r => r.CreateRangeAsync(
                It.IsAny<List<LineaReserva>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<LineaReserva> nuevas, CancellationToken _) => nuevas);

        // Act
        var result = await _service.CreateLineasReservaAsync(
            new List<LineaReserva> { nueva }, 2);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(1));
        Assert.That(result.Value[0].Concepto, Is.EqualTo("Silla infantil"));
    }

    [Test]
    public void CalculateTotalByLineas_WhenLinesExist_ReturnsTotal()
    {
        // Arrange
        var lineas = new List<LineaReserva>
        {
            new() { Subtotal = 20m },
            new() { Subtotal = 30m },
            new() { Subtotal = 15m }
        };

        // Act
        var result = _service.CalculateTotalByLineas(lineas);

        // Assert
        Assert.That(result, Is.EqualTo(65m));
    }

    [Test]
    public void CalculateTotalByLineas_WhenNoLinesExist_ReturnsZero()
    {
        // Arrange
        var lineas = new List<LineaReserva>();

        // Act
        var result = _service.CalculateTotalByLineas(lineas);

        // Assert
        Assert.That(result, Is.EqualTo(0m));
    }

    [Test]
    public async Task GetLineaReservaByIdAsync_WhenLineExists_ReturnsLine()
    {
        // Arrange
        var linea = CrearLineaValida();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(linea);

        // Act
        var result = await _service.GetLineaReservaByIdAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(linea));

        _repositoryMock.Verify(r => r.GetByIdAsync(
            1,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetLineaReservaByIdAsync_WhenLineDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                99,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((LineaReserva?)null);

        // Act
        var result = await _service.GetLineaReservaByIdAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
    }


    [Test]
    public async Task GetLineasByReservaIdAsync_WhenLinesExist_ReturnsLines()
    {
        // Arrange
        var lineas = new List<LineaReserva>
        {
            CrearLineaValida(),
            CrearLineaValida()
        };

        _repositoryMock
            .Setup(r => r.GetByReservaIdAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(lineas);

        // Act
        var result = await _service.GetLineasByReservaIdAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(2));
        Assert.That(result.Value, Is.SameAs(lineas));
    }

    [Test]
    public async Task GetLineasByReservaIdAsync_WhenNoLinesExist_ReturnsEmptyList()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByReservaIdAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LineaReserva>());

        // Act
        var result = await _service.GetLineasByReservaIdAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }


    [Test]
    public async Task UpdateLineaReservaAsync_WhenLineExists_ReturnsUpdatedLine()
    {
        // Arrange
        var linea = CrearLineaValida();

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                1,
                linea,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(linea);

        // Act
        var result = await _service.UpdateLineaReservaAsync(1, linea);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(linea));

        _repositoryMock.Verify(r => r.UpdateAsync(
            1,
            linea,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UpdateLineaReservaAsync_WhenLineDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var linea = CrearLineaValida();

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                99,
                linea,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((LineaReserva?)null);

        // Act
        var result = await _service.UpdateLineaReservaAsync(99, linea);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
    }

    [Test]
    public async Task DeleteLineaReservaAsync_WhenLineExists_ReturnsTrue()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.DeleteAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteLineaReservaAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.True);

        _repositoryMock.Verify(r => r.DeleteAsync(
            1,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DeleteLineaReservaAsync_WhenLineDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.DeleteAsync(
                99,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.DeleteLineaReservaAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
    }


    private static LineaReserva CrearLineaValida()
    {
        return new LineaReserva
        {
            Id = 1,
            ReservaId = 1,
            Concepto = "GPS",
            Cantidad = 2,
            PrecioUnitario = 5m,
            Subtotal = 10m,
            Tipo = default,
            TipoPrecio = default
        };
    }
}