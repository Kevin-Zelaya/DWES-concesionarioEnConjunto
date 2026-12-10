using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;

[TestFixture]
public class RecargoServiceTests
{
    private Mock<IRecargoRepository> _repositoryMock = null!;
    private RecargoService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IRecargoRepository>();
        _service = new RecargoService(_repositoryMock.Object);
    }

    // =========================
    // Helpers
    // =========================

    private static Recargo CrearRecargoValido()
    {
        return new Recargo
        {
            Id = 1,
            Nombre = "Conductor adicional",
            Descripcion = "Recargo por conductor adicional",
            TipoPrecio = default,
            Importe = 15m,
            Activa = true
        };
    }

    private static RecargoCreateRequestDto CrearRequestCreate()
    {
        return new RecargoCreateRequestDto
        {
            Nombre = "Conductor adicional",
            Descripcion = "Recargo por conductor adicional",
            TipoPrecio = default,
            Importe = 15m
        };
    }

    private static RecargoUpdateRequestDto CrearRequestUpdate()
    {
        return new RecargoUpdateRequestDto
        {
            Nombre = "Conductor adicional actualizado",
            Descripcion = "Descripción actualizada",
            TipoPrecio = default,
            Importe = 20m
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
        var recargo = CrearRecargoValido();

        _repositoryMock
            .Setup(r => r.CreateAsync(
                It.IsAny<Recargo>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recargo);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(recargo.Id));
            Assert.That(result.Value.Nombre, Is.EqualTo(recargo.Nombre));
            Assert.That(result.Value.Importe, Is.EqualTo(recargo.Importe));
            Assert.That(result.Value.Activa, Is.True);
        });

        _repositoryMock.Verify(r => r.CreateAsync(
                It.Is<Recargo>(x =>
                    x.Nombre == request.Nombre &&
                    x.Descripcion == request.Descripcion &&
                    x.Importe == request.Importe &&
                    x.Activa),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =========================
    // GetByIdAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenRecargoExists_ReturnsSuccess()
    {
        // Arrange
        const long id = 1;
        var recargo = CrearRecargoValido();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recargo);

        // Act
        var result = await _service.GetByIdAsync(id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(id));
            Assert.That(result.Value.Nombre, Is.EqualTo(recargo.Nombre));
            Assert.That(result.Value.Descripcion, Is.EqualTo(recargo.Descripcion));
            Assert.That(result.Value.Importe, Is.EqualTo(recargo.Importe));
            Assert.That(result.Value.Activa, Is.EqualTo(recargo.Activa));
        });

        _repositoryMock.Verify(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_WhenRecargoDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long id = 999;

        _repositoryMock
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Recargo?)null);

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
    public async Task GetAllAsync_WhenRecargosExist_ReturnsSuccessWithRecargos()
    {
        // Arrange
        var recargos = new List<Recargo>
        {
            CrearRecargoValido(),
            new()
            {
                Id = 2,
                Nombre = "Limpieza especial",
                Descripcion = "Limpieza del vehículo",
                TipoPrecio = default,
                Importe = 25m,
                Activa = true
            }
        };

        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(recargos);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value[0].Nombre, Is.EqualTo("Conductor adicional"));
            Assert.That(result.Value[1].Nombre, Is.EqualTo("Limpieza especial"));
            Assert.That(result.Value[1].Importe, Is.EqualTo(25m));
        });

        _repositoryMock.Verify(r => r.GetAllAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllAsync_WhenNoRecargosExist_ReturnsSuccessWithEmptyList()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Recargo>());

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
    public async Task UpdateAsync_WhenRecargoExists_ReturnsSuccess()
    {
        // Arrange
        const long id = 1;
        var request = CrearRequestUpdate();

        var recargo = new Recargo
        {
            Id = id,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            TipoPrecio = request.TipoPrecio,
            Importe = request.Importe,
            Activa = true
        };

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                id,
                It.IsAny<Recargo>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recargo);

        // Act
        var result = await _service.UpdateAsync(id, request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(id));
            Assert.That(result.Value.Nombre, Is.EqualTo(request.Nombre));
            Assert.That(result.Value.Descripcion, Is.EqualTo(request.Descripcion));
            Assert.That(result.Value.Importe, Is.EqualTo(request.Importe));
        });

        _repositoryMock.Verify(r => r.UpdateAsync(
                id,
                It.Is<Recargo>(x =>
                    x.Nombre == request.Nombre &&
                    x.Descripcion == request.Descripcion &&
                    x.Importe == request.Importe),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateAsync_WhenRecargoDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long id = 999;
        var request = CrearRequestUpdate();

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                id,
                It.IsAny<Recargo>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Recargo?)null);

        // Act
        var result = await _service.UpdateAsync(id, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.Not.Null);

        _repositoryMock.Verify(r => r.UpdateAsync(
                id,
                It.IsAny<Recargo>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenRecargoExists_ReturnsSuccess()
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
    public async Task DeleteAsync_WhenRecargoDoesNotExist_ReturnsFailure()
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