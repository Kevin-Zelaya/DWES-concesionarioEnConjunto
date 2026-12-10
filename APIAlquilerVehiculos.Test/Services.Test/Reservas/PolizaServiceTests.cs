using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;

[TestFixture]
public class PolizaServiceTests
{
    private Mock<IPolizaRepository> _repositoryMock = null!;
    private PolizaService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IPolizaRepository>();
        _service = new PolizaService(_repositoryMock.Object);
    }

    // =========================
    // Helpers
    // =========================

    private static Poliza CrearPolizaValida()
    {
        return new Poliza
        {
            Id = 1,
            Nombre = "Seguro a todo riesgo",
            Descripcion = "Cobertura completa del vehículo",
            IncrementoDiario = 15m,
            Activa = true
        };
    }

    private static PolizaCreateRequestDto CrearRequestCreate()
    {
        return new PolizaCreateRequestDto
        {
            Nombre = "Seguro a todo riesgo",
            Descripcion = "Cobertura completa del vehículo",
            IncrementoDiario = 15m
        };
    }

    private static PolizaUpdateRequestDto CrearRequestUpdate()
    {
        return new PolizaUpdateRequestDto
        {
            Nombre = "Seguro premium",
            Descripcion = "Cobertura premium del vehículo",
            IncrementoDiario = 25m
        };
    }

    // =========================
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_WhenRequestIsValid_ReturnsSuccess()
    {
        // Arrange
        var request = CrearRequestCreate();
        var poliza = CrearPolizaValida();

        _repositoryMock
            .Setup(r => r.CreateAsync(
                It.IsAny<Poliza>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(poliza);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(poliza.Id));
            Assert.That(result.Value.Nombre, Is.EqualTo(poliza.Nombre));
            Assert.That(result.Value.Descripcion, Is.EqualTo(poliza.Descripcion));
            Assert.That(result.Value.IncrementoDiario, Is.EqualTo(poliza.IncrementoDiario));
            Assert.That(result.Value.Activa, Is.True);
        });

        _repositoryMock.Verify(r => r.CreateAsync(
                It.Is<Poliza>(p =>
                    p.Nombre == request.Nombre &&
                    p.Descripcion == request.Descripcion &&
                    p.IncrementoDiario == request.IncrementoDiario &&
                    p.Activa),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =========================
    // GetByIdAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenPolizaExists_ReturnsSuccess()
    {
        // Arrange
        const long id = 1;
        var poliza = CrearPolizaValida();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(poliza);

        // Act
        var result = await _service.GetByIdAsync(id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(id));
            Assert.That(result.Value.Nombre, Is.EqualTo(poliza.Nombre));
            Assert.That(result.Value.Descripcion, Is.EqualTo(poliza.Descripcion));
            Assert.That(result.Value.IncrementoDiario, Is.EqualTo(poliza.IncrementoDiario));
            Assert.That(result.Value.Activa, Is.EqualTo(poliza.Activa));
        });

        _repositoryMock.Verify(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_WhenPolizaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long id = 999;

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Poliza?)null);

        // Act
        var result = await _service.GetByIdAsync(id);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Null);

        _repositoryMock.Verify(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =========================
    // GetAllAsync
    // =========================

    [Test]
    public async Task GetAllAsync_WhenPolizasExist_ReturnsSuccessWithPolizas()
    {
        // Arrange
        var polizas = new List<Poliza>
        {
            CrearPolizaValida(),
            new()
            {
                Id = 2,
                Nombre = "Seguro básico",
                Descripcion = "Cobertura básica del vehículo",
                IncrementoDiario = 5m,
                Activa = true
            }
        };

        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(polizas);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value[0].Nombre, Is.EqualTo("Seguro a todo riesgo"));
            Assert.That(result.Value[1].Nombre, Is.EqualTo("Seguro básico"));
            Assert.That(result.Value[1].IncrementoDiario, Is.EqualTo(5m));
        });

        _repositoryMock.Verify(r => r.GetAllAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllAsync_WhenNoPolizasExist_ReturnsSuccessWithEmptyList()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Poliza>());

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    // =========================
    // UpdateAsync
    // =========================

    [Test]
    public async Task UpdateAsync_WhenPolizaExists_ReturnsSuccess()
    {
        // Arrange
        const long id = 1;
        var request = CrearRequestUpdate();

        var poliza = new Poliza
        {
            Id = id,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            IncrementoDiario = request.IncrementoDiario,
            Activa = true
        };

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                id,
                It.IsAny<Poliza>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(poliza);

        // Act
        var result = await _service.UpdateAsync(id, request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(id));
            Assert.That(result.Value.Nombre, Is.EqualTo(request.Nombre));
            Assert.That(result.Value.Descripcion, Is.EqualTo(request.Descripcion));
            Assert.That(result.Value.IncrementoDiario, Is.EqualTo(request.IncrementoDiario));
            Assert.That(result.Value.Activa, Is.True);
        });

        _repositoryMock.Verify(r => r.UpdateAsync(
                id,
                It.Is<Poliza>(p =>
                    p.Nombre == request.Nombre &&
                    p.Descripcion == request.Descripcion &&
                    p.IncrementoDiario == request.IncrementoDiario),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateAsync_WhenPolizaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long id = 999;
        var request = CrearRequestUpdate();

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                id,
                It.IsAny<Poliza>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Poliza?)null);

        // Act
        var result = await _service.UpdateAsync(id, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Null);

        _repositoryMock.Verify(r => r.UpdateAsync(
                id,
                It.IsAny<Poliza>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenPolizaExists_ReturnsSuccess()
    {
        // Arrange
        const long id = 1;

        _repositoryMock
            .Setup(r => r.DeleteAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.True);

        _repositoryMock.Verify(r => r.DeleteAsync(
                id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task DeleteAsync_WhenPolizaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long id = 999;

        _repositoryMock
            .Setup(r => r.DeleteAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(id);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Null);

        _repositoryMock.Verify(r => r.DeleteAsync(
                id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}