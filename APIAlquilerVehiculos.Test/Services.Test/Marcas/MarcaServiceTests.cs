
using APIAlquilerVehiculos.DTOs.Marcas;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Repositories.Marcas;
using APIAlquilerVehiculos.Services.Marcas;
using Moq;

namespace APIAlquilerVehiculos.Test.Services.Test.Marcas;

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

    // --------------------------------------------------
    // GET ALL
    // --------------------------------------------------

    [Test]
    public async Task GetAllAsync_ConMarcas_DevuelveListaDeMarcas()
    {
        var marcas = new List<Marca>
        {
            new() { Id = 1, Nombre = "Toyota", Pais = "Japón", Wb = "https://toyota.com" },
            new() { Id = 2, Nombre = "BMW", Pais = "Alemania", Wb = "https://bmw.com" }
        };

        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(marcas);

        var resultado = await _service.GetAllAsync();

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value, Has.Count.EqualTo(2));
        Assert.That(resultado.Value[0].Nombre, Is.EqualTo("Toyota"));
        Assert.That(resultado.Value[1].Nombre, Is.EqualTo("BMW"));

        _repositoryMock.Verify(r =>
            r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllAsync_SinMarcas_DevuelveListaVacia()
    {
        _repositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Marca>());

        var resultado = await _service.GetAllAsync();

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value, Is.Empty);
    }

    // --------------------------------------------------
    // GET PAGINATED
    // --------------------------------------------------

    [Test]
    public async Task GetPaginatedMarcasAsync_ConParametrosValidos_DevuelveMarcasPaginadas()
    {
        var marcas = new List<Marca>
        {
            new() { Id = 1, Nombre = "Toyota", Pais = "Japón", Wb = "https://toyota.com" },
            new() { Id = 2, Nombre = "BMW", Pais = "Alemania", Wb = "https://bmw.com" }
        };

        _repositoryMock
            .Setup(r => r.GetPaginatedMarcasAsync(
                1, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((marcas, 2, 1, false, false));

        var resultado = await _service.GetPaginatedMarcasAsync(1, 2);

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value.Items, Has.Count.EqualTo(2));
        Assert.That(resultado.Value.Count, Is.EqualTo(2));
        Assert.That(resultado.Value.TotalPages, Is.EqualTo(1));
        Assert.That(resultado.Value.HasPreviusPage, Is.False);
        Assert.That(resultado.Value.HasNextPage, Is.False);

        _repositoryMock.Verify(r =>
            r.GetPaginatedMarcasAsync(
                1, 2, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestCase(0, 10)]
    [TestCase(1, 0)]
    [TestCase(-1, 10)]
    [TestCase(1, -5)]
    public async Task GetPaginatedMarcasAsync_ConParametrosInvalidos_DevuelveError(
        int pageNumber, int pageSize)
    {
        var resultado = await _service.GetPaginatedMarcasAsync(
            pageNumber, pageSize);

        Assert.That(resultado.IsFailure, Is.True);
        Assert.That(
            (int)resultado.Error.StatusCode,
            Is.EqualTo(400));

        _repositoryMock.Verify(r =>
            r.GetPaginatedMarcasAsync(
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // --------------------------------------------------
    // GET BY ID
    // --------------------------------------------------

    [Test]
    public async Task GetByIdAsync_ConMarcaExistente_DevuelveMarca()
    {
        var marca = new Marca
        {
            Id = 1,
            Nombre = "Toyota",
            Pais = "Japón",
            Wb = "https://toyota.com"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(marca);

        var resultado = await _service.GetByIdAsync(1);

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value.Id, Is.EqualTo(1));
        Assert.That(resultado.Value.Nombre, Is.EqualTo("Toyota"));
        Assert.That(resultado.Value.Pais, Is.EqualTo("Japón"));
        Assert.That(resultado.Value.Wb, Is.EqualTo("https://toyota.com"));
    }

    [Test]
    public async Task GetByIdAsync_ConMarcaInexistente_DevuelveNotFound()
    {
        _repositoryMock
            .Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        var resultado = await _service.GetByIdAsync(99);

        Assert.That(resultado.IsFailure, Is.True);
        Assert.That(
            (int)resultado.Error.StatusCode,
            Is.EqualTo(404));
    }

    // --------------------------------------------------
    // GET BY NAME
    // --------------------------------------------------

    [Test]
    public async Task GetByNombreAsync_ConMarcaExistente_DevuelveMarca()
    {
        var marca = new Marca
        {
            Id = 1,
            Nombre = "Toyota",
            Pais = "Japón",
            Wb = "https://toyota.com"
        };

        _repositoryMock
            .Setup(r => r.GetByNombreAsync(
                "Toyota", It.IsAny<CancellationToken>()))
            .ReturnsAsync(marca);

        var resultado = await _service.GetByNombreAsync("Toyota");

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value.Nombre, Is.EqualTo("Toyota"));
        Assert.That(resultado.Value.Pais, Is.EqualTo("Japón"));
    }

    [Test]
    public async Task GetByNombreAsync_ConMarcaInexistente_DevuelveNotFound()
    {
        _repositoryMock
            .Setup(r => r.GetByNombreAsync(
                "Desconocida", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        var resultado = await _service.GetByNombreAsync("Desconocida");

        Assert.That(resultado.IsFailure, Is.True);
        Assert.That(
            (int)resultado.Error.StatusCode,
            Is.EqualTo(404));
    }

    // --------------------------------------------------
    // CREATE
    // --------------------------------------------------

    [Test]
    public async Task CreateAsync_ConDatosValidos_CreaYDevuelveMarca()
    {
        var dto = new CreateMarcaDto
        {
            Nombre = "Toyota",
            Pais = "Japón",
            Wb = "https://toyota.com"
        };

        _repositoryMock
            .Setup(r => r.CreateAsync(
                It.IsAny<Marca>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca marca, CancellationToken _) =>
            {
                marca.Id = 1;
                return marca;
            });

        var resultado = await _service.CreateAsync(dto);

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value.Id, Is.EqualTo(1));
        Assert.That(resultado.Value.Nombre, Is.EqualTo("Toyota"));
        Assert.That(resultado.Value.Pais, Is.EqualTo("Japón"));
        Assert.That(resultado.Value.Wb, Is.EqualTo("https://toyota.com"));

        _repositoryMock.Verify(r =>
            r.CreateAsync(
                It.Is<Marca>(m =>
                    m.Nombre == dto.Nombre &&
                    m.Pais == dto.Pais &&
                    m.Wb == dto.Wb),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // --------------------------------------------------
    // UPDATE
    // --------------------------------------------------

    [Test]
    public async Task UpdateAsync_ConMarcaExistente_ActualizaYDevuelveMarca()
    {
        var dto = new UpdateMarcaDto
        {
            Nombre = "Toyota Actualizada",
            Pais = "Japón",
            Wb = "https://toyota.com"
        };

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                It.IsAny<Marca>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca marca, CancellationToken _) => marca);

        var resultado = await _service.UpdateAsync(1, dto);

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value.Id, Is.EqualTo(1));
        Assert.That(resultado.Value.Nombre, Is.EqualTo("Toyota Actualizada"));

        _repositoryMock.Verify(r =>
            r.UpdateAsync(
                It.Is<Marca>(m =>
                    m.Id == 1 &&
                    m.Nombre == dto.Nombre &&
                    m.Pais == dto.Pais &&
                    m.Wb == dto.Wb),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateAsync_ConMarcaInexistente_DevuelveNotFound()
    {
        var dto = new UpdateMarcaDto
        {
            Nombre = "Toyota",
            Pais = "Japón",
            Wb = "https://toyota.com"
        };

        _repositoryMock
            .Setup(r => r.UpdateAsync(
                It.IsAny<Marca>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        var resultado = await _service.UpdateAsync(99, dto);

        Assert.That(resultado.IsFailure, Is.True);
        Assert.That(
            (int)resultado.Error.StatusCode,
            Is.EqualTo(404));
    }

    // --------------------------------------------------
    // DELETE
    // --------------------------------------------------

    [Test]
    public async Task DeleteAsync_ConMarcaExistente_DevuelveTrue()
    {
        _repositoryMock
            .Setup(r => r.DeleteAsync(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _service.DeleteAsync(1);

        Assert.That(resultado.IsSuccess, Is.True);
        Assert.That(resultado.Value, Is.True);

        _repositoryMock.Verify(r =>
            r.DeleteAsync(1, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task DeleteAsync_ConMarcaInexistente_DevuelveNotFound()
    {
        _repositoryMock
            .Setup(r => r.DeleteAsync(
                99, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _service.DeleteAsync(99);

        Assert.That(resultado.IsFailure, Is.True);
        Assert.That(
            (int)resultado.Error.StatusCode,
            Is.EqualTo(404));
    }
}
