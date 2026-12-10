using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Errors.Common;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;

[TestFixture]
public class ExtraServiceTests
{
    private Mock<IExtraRepository> _extraRepositoryMock = null!;
    private ExtraService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _extraRepositoryMock = new Mock<IExtraRepository>();
        _service = new ExtraService(_extraRepositoryMock.Object);
    }


    [Test]
    public async Task CreateAsync_WhenExtraIsValid_ReturnsCreatedExtra()
    {
        // Arrange
        var request = new ExtraCreateRequestDto
        {
            Nombre = "GPS",
            Descripcion = "Sistema de navegación",
            Precio = 5m,
            TipoPrecio = default
        };

        var extraCreado = new Extra
        {
            Id = 1,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            Precio = request.Precio,
            TipoPrecio = request.TipoPrecio,
            Activa = true
        };

        _extraRepositoryMock
            .Setup(r => r.CreateAsync(
                It.IsAny<Extra>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(extraCreado);

        // Act
        var result = await _service.CreateAsync(request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(1));
            Assert.That(result.Value.Nombre, Is.EqualTo("GPS"));
            Assert.That(result.Value.Descripcion, Is.EqualTo("Sistema de navegación"));
            Assert.That(result.Value.Precio, Is.EqualTo(5m));
            Assert.That(result.Value.Activa, Is.True);
        });

        _extraRepositoryMock.Verify(r => r.CreateAsync(
                It.Is<Extra>(e =>
                    e.Nombre == request.Nombre &&
                    e.Descripcion == request.Descripcion &&
                    e.Precio == request.Precio &&
                    e.Activa),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_WhenExtraExists_ReturnsExtra()
    {
        // Arrange
        var extra = CrearExtraValido();

        _extraRepositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(extra);

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(extra.Id));
            Assert.That(result.Value.Nombre, Is.EqualTo(extra.Nombre));
            Assert.That(result.Value.Descripcion, Is.EqualTo(extra.Descripcion));
            Assert.That(result.Value.Precio, Is.EqualTo(extra.Precio));
            Assert.That(result.Value.Activa, Is.EqualTo(extra.Activa));
        });

        _extraRepositoryMock.Verify(
            r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_WhenExtraDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _extraRepositoryMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Extra?)null);

        // Act
        var result = await _service.GetByIdAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());

        _extraRepositoryMock.Verify(
            r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Test]
    public async Task GetAllAsync_WhenExtrasExist_ReturnsAllExtras()
    {
        // Arrange
        var extras = new List<Extra>
        {
            CrearExtraValido(1, "GPS"),
            CrearExtraValido(2, "Silla infantil"),
            CrearExtraValido(3, "WiFi")
        };

        _extraRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(extras);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(3));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value[0].Nombre, Is.EqualTo("GPS"));
            Assert.That(result.Value[1].Nombre, Is.EqualTo("Silla infantil"));
            Assert.That(result.Value[2].Nombre, Is.EqualTo("WiFi"));
        });

        _extraRepositoryMock.Verify(
            r => r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllAsync_WhenNoExtrasExist_ReturnsEmptyList()
    {
        // Arrange
        _extraRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Extra>());

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);

        _extraRepositoryMock.Verify(
            r => r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Test]
    public async Task UpdateAsync_WhenExtraExists_ReturnsUpdatedExtra()
    {
        // Arrange
        var request = new ExtraUpdateRequestDto
        {
            Nombre = "GPS Premium",
            Descripcion = "Sistema de navegación avanzado",
            Precio = 8m,
            TipoPrecio = default,
            Activa = true
        };

        var extraActualizado = new Extra
        {
            Id = 1,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            Precio = request.Precio,
            TipoPrecio = request.TipoPrecio,
            Activa = request.Activa
        };

        _extraRepositoryMock
            .Setup(r => r.UpdateAsync(
                1,
                It.IsAny<Extra>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(extraActualizado);

        // Act
        var result = await _service.UpdateAsync(1, request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(1));
            Assert.That(result.Value.Nombre, Is.EqualTo("GPS Premium"));
            Assert.That(result.Value.Descripcion, Is.EqualTo("Sistema de navegación avanzado"));
            Assert.That(result.Value.Precio, Is.EqualTo(8m));
            Assert.That(result.Value.Activa, Is.True);
        });

        _extraRepositoryMock.Verify(r => r.UpdateAsync(
                1,
                It.Is<Extra>(e =>
                    e.Nombre == request.Nombre &&
                    e.Descripcion == request.Descripcion &&
                    e.Precio == request.Precio &&
                    e.Activa == request.Activa),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateAsync_WhenExtraDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var request = new ExtraUpdateRequestDto
        {
            Nombre = "GPS",
            Descripcion = "Sistema de navegación",
            Precio = 5m,
            TipoPrecio = default,
            Activa = true
        };

        _extraRepositoryMock
            .Setup(r => r.UpdateAsync(
                99,
                It.IsAny<Extra>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Extra?)null);

        // Act
        var result = await _service.UpdateAsync(99, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());

        _extraRepositoryMock.Verify(r => r.UpdateAsync(
                99,
                It.IsAny<Extra>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Test]
    public async Task DeleteAsync_WhenExtraExists_ReturnsTrue()
    {
        // Arrange
        _extraRepositoryMock
            .Setup(r => r.DeleteAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.True);

        _extraRepositoryMock.Verify(
            r => r.DeleteAsync(1, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task DeleteAsync_WhenExtraDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _extraRepositoryMock
            .Setup(r => r.DeleteAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());

        _extraRepositoryMock.Verify(
            r => r.DeleteAsync(99, It.IsAny<CancellationToken>()),
            Times.Once);
    }


    private static Extra CrearExtraValido(
        long id = 1,
        string nombre = "GPS")
    {
        return new Extra
        {
            Id = id,
            Nombre = nombre,
            Descripcion = "Sistema de navegación GPS",
            Precio = 5m,
            TipoPrecio = default,
            Activa = true
        };
    }

}