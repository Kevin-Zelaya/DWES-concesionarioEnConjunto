using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.DTOs.Marcas;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Repositories.Marcas;
using APIAlquilerVehiculos.Services.Marcas;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Marcas;

/// <summary>
/// Tests unitarios de <see cref="MarcaService"/>.
/// El repositorio se sustituye por un mock (Moq), así solo probamos la lógica del servicio:
/// validación de parámetros, conversión entidad → DTO y los caminos de éxito/error del patrón Result.
/// </summary>
[TestFixture]
public class MarcaServiceTests
{
    private Mock<IMarcaRepository> _repositoryMock = null!;
    private MarcaService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repositoryMock = new Mock<IMarcaRepository>();
        _service = new MarcaService(_repositoryMock.Object);
    }

    // =========================
    // GetAllAsync
    // =========================

    [Test]
    public async Task GetAllAsync_WhenMarcasExist_ReturnsMappedDtos()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([CrearMarca(1, "Seat"), CrearMarca(2, "Kia")]);

        // Act
        var result = await _service.GetAllAsync();

        // Assert: el servicio devuelve un DTO por cada entidad, con los mismos datos
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Select(m => m.Nombre), Is.EqualTo(new[] { "Seat", "Kia" }));
        Assert.Multiple(() =>
        {
            Assert.That(result.Value[0].Id, Is.EqualTo(1));
            Assert.That(result.Value[0].Pais, Is.EqualTo("España"));
            Assert.That(result.Value[0].Wb, Is.EqualTo("https://seat.es"));
        });
    }

    [Test]
    public async Task GetAllAsync_WhenNoMarcas_ReturnsEmptyList()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        // Act
        var result = await _service.GetAllAsync();

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);
    }

    // =========================
    // GetPaginatedMarcasAsync
    // =========================

    // Cada caso prueba una de las dos condiciones del "if (pageNumber < 1 || pageSize < 1)"
    [TestCase(0, 10)]
    [TestCase(1, 0)]
    public async Task GetPaginatedMarcasAsync_WhenParametersAreInvalid_ReturnsBadRequest(int page, int size)
    {
        // Act
        var result = await _service.GetPaginatedMarcasAsync(page, size);

        // Assert: error 400 y el repositorio ni se llega a llamar
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));

        _repositoryMock.Verify(
            r => r.GetPaginatedMarcasAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetPaginatedMarcasAsync_WhenParametersAreValid_ReturnsPage()
    {
        // Arrange: el repositorio devuelve una tupla con los elementos y los metadatos de paginación
        _repositoryMock
            .Setup(r => r.GetPaginatedMarcasAsync(2, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([CrearMarca(2, "Kia")], 3, 3, true, true));

        // Act
        var result = await _service.GetPaginatedMarcasAsync(2, 1);

        // Assert: los metadatos pasan tal cual al PaginatedResouce
        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Items.Single().Nombre, Is.EqualTo("Kia"));
            Assert.That(result.Value.Count, Is.EqualTo(3));
            Assert.That(result.Value.TotalPages, Is.EqualTo(3));
            Assert.That(result.Value.HasPreviusPage, Is.True);
            Assert.That(result.Value.HasNextPage, Is.True);
        });
    }

    // =========================
    // GetByIdAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenMarcaExists_ReturnsDto()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearMarca(1, "Seat"));

        // Act
        var result = await _service.GetByIdAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Nombre, Is.EqualTo("Seat"));
    }

    [Test]
    public async Task GetByIdAsync_WhenMarcaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        // Act
        var result = await _service.GetByIdAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // =========================
    // GetByNombreAsync
    // =========================

    [Test]
    public async Task GetByNombreAsync_WhenMarcaExists_ReturnsDto()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByNombreAsync("Seat", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearMarca(1, "Seat"));

        // Act
        var result = await _service.GetByNombreAsync("Seat");

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(1));
    }

    [Test]
    public async Task GetByNombreAsync_WhenMarcaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.GetByNombreAsync("Nada", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        // Act
        var result = await _service.GetByNombreAsync("Nada");

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // =========================
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_WhenDtoIsValid_PassesEntityToRepositoryAndReturnsDto()
    {
        // Arrange
        var dto = new CreateMarcaDto { Nombre = "Seat", Pais = "España", Wb = "https://seat.es" };

        // El mock devuelve la misma entidad que recibe, pero con Id asignado (como haría la BD)
        _repositoryMock
            .Setup(r => r.CreateAsync(It.IsAny<Marca>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca m, CancellationToken _) => { m.Id = 7; return m; });

        // Act
        var result = await _service.CreateAsync(dto);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(7));
        Assert.That(result.Value.Nombre, Is.EqualTo("Seat"));

        _repositoryMock.Verify(r => r.CreateAsync(
                It.Is<Marca>(m => m.Nombre == "Seat" && m.Pais == "España" && m.Wb == "https://seat.es"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // =========================
    // UpdateAsync
    // =========================

    [Test]
    public async Task UpdateAsync_WhenMarcaExists_ReturnsUpdatedDto()
    {
        // Arrange
        var dto = new UpdateMarcaDto { Nombre = "Seat Nueva", Pais = "España", Wb = "https://seat.com" };

        _repositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Marca>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca m, CancellationToken _) => m);

        // Act
        var result = await _service.UpdateAsync(3, dto);

        // Assert: el servicio construye la entidad con el id de la ruta
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(3));
        Assert.That(result.Value.Nombre, Is.EqualTo("Seat Nueva"));
    }

    [Test]
    public async Task UpdateAsync_WhenMarcaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.UpdateAsync(It.IsAny<Marca>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        // Act
        var result = await _service.UpdateAsync(99, new UpdateMarcaDto());

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenMarcaExists_ReturnsTrue()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.DeleteAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.True);
    }

    [Test]
    public async Task DeleteAsync_WhenMarcaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.DeleteAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(99);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // =========================
    // Helpers
    // =========================

    private static Marca CrearMarca(long id, string nombre) => new()
    {
        Id = id,
        Nombre = nombre,
        Pais = "España",
        Wb = $"https://{nombre.ToLower()}.es",
        Activo = true
    };
}
