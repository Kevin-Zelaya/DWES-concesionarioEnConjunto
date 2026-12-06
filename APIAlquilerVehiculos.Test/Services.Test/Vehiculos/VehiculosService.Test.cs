using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
using APIAlquilerVehiculos.Repositories.Taller;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Vehiculo;
using Moq;

namespace APIAlquilerVehiculos.Test.Services.Test.Vehiculos;

[TestFixture]
public class VehiculoServiceTests
{
    private const string VehiculoId = "ABCDEFGHIJK";
    private Mock<ICache> _cacheMock = null!;
    private Mock<IVehiculosRepository> _repositoryMock = null!;
    private Mock<IParteRepository> _parteRepositoryMock = null!;
    private Mock<IReservaRepository> _reservaRepositoryMock = null!;
    private Mock<IImagenRepository> _imagenRepositoryMock = null!;
    private VehiculoService _service = null!;

    [SetUp]
    public void Setup()
    {
        _cacheMock = new Mock<ICache>();
        _repositoryMock = new Mock<IVehiculosRepository>();
        _parteRepositoryMock = new Mock<IParteRepository>();
        _reservaRepositoryMock = new Mock<IReservaRepository>();
        _imagenRepositoryMock = new Mock<IImagenRepository>();

        _service = new VehiculoService(
            _cacheMock.Object,
            _repositoryMock.Object,
            _parteRepositoryMock.Object,
            _reservaRepositoryMock.Object,
            _imagenRepositoryMock.Object);
    }

    [Test]
    public async Task GetAllAsync_ConVehiculos_DevuelveDtosDeRespuesta()
    {
        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([CrearVehiculo()]);

        var result = await _service.GetAllAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Has.Count.EqualTo(1));
            Assert.That(result.Value[0].Id, Is.EqualTo(VehiculoId));
            Assert.That(result.Value[0].Matricula, Is.EqualTo("1234ABC"));
        });
    }

    [Test]
    public async Task GetCatalogosAsync_ConParametrosInvalidos_DevuelveFallo()
    {
        var result = await _service.GetCatalogosAsync(
            DateTime.Now.AddDays(2), pageSice: 0);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetCatalogosAsync_ConFechaDeInicioPasada_DevuelveFallo()
    {
        var result = await _service.GetCatalogosAsync(DateTime.Now.AddDays(-1));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetCatalogosAsync_ConFechaFinalAnteriorAlInicio_DevuelveFallo()
    {
        var inicio = DateTime.Now.AddDays(2);
        var result = await _service.GetCatalogosAsync(inicio, inicio.AddHours(-1));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetCatalogosAsync_ConAlquilerSuperiorATreintaDias_DevuelveFallo()
    {
        var inicio = DateTime.Now.AddDays(2);
        var result = await _service.GetCatalogosAsync(inicio, inicio.AddDays(31));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetCatalogosAsync_ConVehiculosDisponiblesYReservaSolapada_DevuelveCatalogoFiltrado()
    {
        var inicio = DateTime.Now.AddDays(2);
        var final = inicio.AddDays(1);
        var disponible = CrearVehiculo();
        var reservada = CrearVehiculo("KLMNOPQRSTU", "5678DEF");
        var noDisponible = CrearVehiculo("VWXYZABCDEF", "9999AAA");
        noDisponible.Estado = EstadoEnum.EnAlquiler;

        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([disponible, reservada, noDisponible]);
        _reservaRepositoryMock
            .Setup(x => x.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()))
            .Returns((string id, DateTime _, DateTime __, long? ___, CancellationToken ____) =>
                Task.FromResult(id == reservada.Id));

        var result = await _service.GetCatalogosAsync(inicio, final);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Has.Count.EqualTo(1));
            Assert.That(result.Value[0].Matricula, Is.EqualTo(disponible.Matricula));
            Assert.That(result.Value[0].PrecioDeAlquilerSegunfechas, Is.GreaterThan(0));
        });
        _reservaRepositoryMock.Verify(
            x => x.ExistsReservaSolapadaAsync(
                disponible.Id, inicio, final, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetCatalogosAsync_ConCategoriaYPaginacion_AplicaAmbosFiltros()
    {
        var inicio = DateTime.Now.AddDays(2);
        var final = inicio.AddDays(1);
        var vehiculoUno = CrearVehiculo();
        var vehiculoDos = CrearVehiculo("KLMNOPQRSTU", "5678DEF");
        var otraCategoria = CrearVehiculo("VWXYZABCDEF", "9999AAA");
        otraCategoria.categoria = CategoriaEnum.Suv;

        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([vehiculoUno, vehiculoDos, otraCategoria]);
        _reservaRepositoryMock
            .Setup(x => x.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()))
            .Returns((string _, DateTime __, DateTime ___, long? ____, CancellationToken _____) =>
                Task.FromResult(false));

        var result = await _service.GetCatalogosAsync(
            inicio,
            final,
            CategoriaEnum.Sedan,
            pageSice: 1,
            currentPage: 2);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Has.Count.EqualTo(1));
            Assert.That(result.Value[0].Matricula, Is.EqualTo(vehiculoDos.Matricula));
        });
    }

    [Test]
    public async Task GetByIdAsync_ConVehiculoEnCache_DevuelveElVehiculoSinConsultarRepositorio()
    {
        var vehiculo = CrearVehiculo();
        _cacheMock.Setup(x => x.GetTAsync<Vehiculo>(vehiculo.Id))
            .ReturnsAsync(vehiculo);

        var result = await _service.GetByIdAsync(vehiculo.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(vehiculo.Id));
        _repositoryMock.Verify(x => x.GetByIdAsync(
            It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _cacheMock.Verify(x => x.SetAsync(vehiculo.Id, vehiculo, null), Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_SinVehiculoEnCache_ConsultaRepositorioYActualizaCache()
    {
        var vehiculo = CrearVehiculo();
        _cacheMock.Setup(x => x.GetTAsync<Vehiculo>(vehiculo.Id))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock.Setup(x => x.GetByIdAsync(vehiculo.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);

        var result = await _service.GetByIdAsync(vehiculo.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Matricula, Is.EqualTo(vehiculo.Matricula));
        _cacheMock.Verify(x => x.SetAsync(vehiculo.Id, vehiculo, null), Times.Once);
    }

    [Test]
    public async Task GetByIdAsync_CuandoNoExiste_DevuelveFallo()
    {
        _cacheMock.Setup(x => x.GetTAsync<Vehiculo>(It.IsAny<string>()))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock.Setup(x => x.GetByIdAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.GetByIdAsync("NOEXISTE");

        Assert.That(result.IsFailure, Is.True);
        _cacheMock.Verify(
            x => x.SetAsync(It.IsAny<string>(), It.IsAny<Vehiculo>(), null),
            Times.Never);
    }

    [Test]
    public async Task GetByMatriculaAsync_ConFechaPasada_DevuelveFalloSinConsultarDatos()
    {
        var result = await _service.GetByMatriculaAsync(
            "1234ABC", DateTime.Now.AddDays(-1));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetByMatriculaAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetByMatriculaAsync_ConVehiculoEnCache_DevuelveVehiculoYCalculaPrecio()
    {
        var vehiculo = CrearVehiculo();
        var inicio = DateTime.Now.AddDays(2);
        var final = inicio.AddDays(1);
        var precioPorDiaOriginal = vehiculo.precioPorDia;
        _cacheMock.Setup(x => x.GetTAsync<Vehiculo>(vehiculo.Matricula))
            .ReturnsAsync(vehiculo);

        var result = await _service.GetByMatriculaAsync(
            vehiculo.Matricula, inicio, final: final);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Matricula, Is.EqualTo(vehiculo.Matricula));
            Assert.That(result.Value.PrecioPorDia, Is.EqualTo(precioPorDiaOriginal));
        });
        _repositoryMock.Verify(
            x => x.GetByMatriculaAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _cacheMock.Verify(x => x.SetAsync(vehiculo.Matricula, vehiculo, null), Times.Once);
    }

    [Test]
    public async Task GetByMatriculaAsync_SinVehiculoEnCache_ConsultaRepositorio()
    {
        var vehiculo = CrearVehiculo();
        var precioPorDiaOriginal = vehiculo.precioPorDia;
        var inicio = DateTime.Now.AddDays(2);
        _cacheMock.Setup(x => x.GetTAsync<Vehiculo>(vehiculo.Matricula))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(
                vehiculo.Matricula, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);

        var result = await _service.GetByMatriculaAsync(vehiculo.Matricula, inicio);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.PrecioPorDia, Is.EqualTo(precioPorDiaOriginal * 30));
        _cacheMock.Verify(x => x.SetAsync(vehiculo.Matricula, vehiculo, null), Times.Once);
    }

    [Test]
    public async Task GetByMatriculaAsync_CuandoNoExiste_DevuelveFallo()
    {
        var inicio = DateTime.Now.AddDays(2);
        _cacheMock.Setup(x => x.GetTAsync<Vehiculo>(It.IsAny<string>()))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.GetByMatriculaAsync("NOEXISTE", inicio);

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task CreateAsync_ConMatriculaDuplicada_DevuelveFallo()
    {
        var vehiculo = CrearVehiculo();
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(
                vehiculo.Matricula, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);

        var result = await _service.CreateAsync(CrearCreateDto(vehiculo.Matricula));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.CreateAsync(It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task CreateAsync_ConMatriculaNueva_CreaYDevuelveElVehiculo()
    {
        var dto = CrearCreateDto("9876XYZ");
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(
                dto.Matricula, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);
        _imagenRepositoryMock.Setup(x => x.CreateAlbumAsync())
            .ReturnsAsync(new Album { Id = 42 });
        _repositoryMock
            .Setup(x => x.CreateAsync(
                It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo vehiculo, CancellationToken _) =>
            {
                vehiculo.Id = VehiculoId;
                return vehiculo;
            });

        var result = await _service.CreateAsync(dto);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(VehiculoId));
            Assert.That(result.Value.Matricula, Is.EqualTo(dto.Matricula));
            Assert.That(result.Value.Imagenes, Is.EqualTo(42));
            Assert.That(result.Value.PrecioPorDia, Is.EqualTo((decimal)dto.PrecioPorDia));
        });
        _repositoryMock.Verify(
            x => x.CreateAsync(
                It.Is<Vehiculo>(v => v.Matricula == dto.Matricula && v.AlbumId == 42),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task CreateAsync_CuandoNoSePuedeCrearAlbum_DevuelveFallo()
    {
        var dto = CrearCreateDto("9876XYZ");
        _repositoryMock.Setup(x => x.GetByMatriculaAsync(
                dto.Matricula, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);
        _imagenRepositoryMock.Setup(x => x.CreateAlbumAsync())
            .ReturnsAsync((Album?)null);

        var result = await _service.CreateAsync(dto);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.CreateAsync(It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateAsync_ConMatriculaDuplicada_DevuelveFallo()
    {
        var dto = CrearUpdateDto("5678DEF");
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(dto.Matricula!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearVehiculo("KLMNOPQRSTU", dto.Matricula!));

        var result = await _service.UpdateAsync(VehiculoId, dto);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateAsync_CuandoVehiculoNoExiste_DevuelveFallo()
    {
        var dto = CrearUpdateDto("9876XYZ");
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(dto.Matricula!, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock
            .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.UpdateAsync(VehiculoId, dto);

        Assert.That(result.IsFailure, Is.True);
    }

    // [Test]
    // public async Task UpdateAsync_ConVehiculoExistente_ActualizaEntidadYCache()
    // {
    //     var existing = CrearVehiculo();
    //     var dto = CrearUpdateDto("9876XYZ");
    //     dto.Estado = EstadoEnum.Retirado;
    //     _repositoryMock
    //         .Setup(x => x.GetByMatriculaAsync(dto.Matricula!, It.IsAny<CancellationToken>()))
    //         .ReturnsAsync((Vehiculo?)null);
    //     _repositoryMock
    //         .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
    //         .ReturnsAsync(existing);
    //     _repositoryMock
    //         .Setup(x => x.UpdateAsync(
    //             It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()))
    //         .ReturnsAsync((Vehiculo vehiculo, CancellationToken _) => vehiculo);

    //     var result = await _service.UpdateAsync(VehiculoId, dto);

    //     Assert.Multiple(() =>
    //     {
    //         Assert.That(result.IsSuccess, Is.True);
    //         Assert.That(result.Value.Id, Is.EqualTo(VehiculoId));
    //         Assert.That(result.Value.Matricula, Is.EqualTo(dto.Matricula));
    //         Assert.That(result.Value.Estado, Is.EqualTo(existing.Estado));
    //     });
    //     _repositoryMock.Verify(
    //         x => x.UpdateAsync(
    //             It.Is<Vehiculo>(v =>
    //                 v.Id == VehiculoId &&
    //                 v.Matricula == dto.Matricula &&
    //                 v.Estado == existing.Estado),
    //             It.IsAny<CancellationToken>()),
    //         Times.Once);
    //     _cacheMock.Verify(
    //         x => x.SetAsync(VehiculoId, It.IsAny<Vehiculo>(), null),
    //         Times.Once);
    // }

    [Test]
    public async Task DeleteAsync_CuandoVehiculoNoExiste_DevuelveFallo()
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsFailure, Is.True);
        _parteRepositoryMock.Verify(
            x => x.TieneParteAbiertoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task DeleteAsync_CuandoVehiculoNoEstaDisponible_DevuelveFallo()
    {
        var vehiculo = CrearVehiculo();
        vehiculo.Estado = EstadoEnum.EnAlquiler;
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsFailure, Is.True);
        _parteRepositoryMock.Verify(
            x => x.TieneParteAbiertoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task DeleteAsync_ConParteAbierto_DevuelveFallo()
    {
        ConfigurarVehiculoParaBaja();
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsFailure, Is.True);
        _reservaRepositoryMock.Verify(
            x => x.ExistenReservasActivasAsync(
                It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task DeleteAsync_ConReservasActivas_DevuelveFallo()
    {
        var vehiculo = ConfigurarVehiculoParaBaja();
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _reservaRepositoryMock.Setup(x => x.ExistenReservasActivasAsync(
                vehiculo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task DeleteAsync_CuandoRepositorioNoElimina_DevuelveFallo()
    {
        ConfigurarVehiculoParaBaja();
        ConfigurarSinRestriccionesDeBaja();
        _repositoryMock.Setup(x => x.DeleteAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task DeleteAsync_SinRestricciones_EliminaVehiculo()
    {
        ConfigurarVehiculoParaBaja();
        ConfigurarSinRestriccionesDeBaja();
        _repositoryMock.Setup(x => x.DeleteAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsSuccess, Is.True);
        _repositoryMock.Verify(
            x => x.DeleteAsync(VehiculoId, It.IsAny<CancellationToken>()),
            Times.Once);
        _cacheMock.Verify(x => x.RemoveAsync(VehiculoId), Times.Once);
        _imagenRepositoryMock.Verify(x => x.DeleteAlbumAsync(1), Times.Once);
    }

    [Test]
    public async Task AñadirImagen_CuandoVehiculoExisteYRepositorioAñadeImagen_DevuelveVehiculo()
    {
        var vehiculo = CrearVehiculo();
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);
        _imagenRepositoryMock.Setup(x => x.AddImagenAsync(
                "foto.jpg", vehiculo.AlbumId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Imagen());

        var result = await _service.AñadirImagen(VehiculoId, "foto.jpg");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(VehiculoId));
        _imagenRepositoryMock.Verify(x => x.AddImagenAsync(
            "foto.jpg", vehiculo.AlbumId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task AñadirImagen_CuandoRepositorioNoPuedeAñadir_DevuelveFallo()
    {
        var vehiculo = CrearVehiculo();
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);
        _imagenRepositoryMock.Setup(x => x.AddImagenAsync(
                It.IsAny<string>(), vehiculo.AlbumId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Imagen?)null);

        var result = await _service.AñadirImagen(VehiculoId, "foto.jpg");

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task BorrarImagen_CuandoRepositorioEliminaImagen_DevuelveVehiculo()
    {
        var vehiculo = CrearVehiculo();
        var imageId = Guid.NewGuid();
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);
        _imagenRepositoryMock.Setup(x => x.DeleteImagenAsync(
                imageId, vehiculo.AlbumId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.BorrarImagen(VehiculoId, imageId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(VehiculoId));
    }

    [Test]
    public async Task BorrarImagen_CuandoRepositorioFalla_DevuelveFallo()
    {
        var vehiculo = CrearVehiculo();
        var imageId = Guid.NewGuid();
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);
        _imagenRepositoryMock.Setup(x => x.DeleteImagenAsync(
                imageId, vehiculo.AlbumId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.BorrarImagen(VehiculoId, imageId);

        Assert.That(result.IsFailure, Is.True);
    }

    [TestCase(0, 10)]
    [TestCase(1, 0)]
    public async Task GetPaginatedVehiculosAsync_ConParametrosInvalidos_DevuelveFallo(
        int pageNumber, int pageSize)
    {
        var result = await _service.GetPaginatedVehiculosAsync(pageNumber, pageSize);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetPaginatedVehiculosAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetPaginatedVehiculosAsync_ConParametrosValidos_DevuelvePaginaYMetadatos()
    {
        var vehiculo = CrearVehiculo();
        _repositoryMock.Setup(x => x.GetPaginatedVehiculosAsync(
                2, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([vehiculo], 3, 3, true, true));

        var result = await _service.GetPaginatedVehiculosAsync(2, 1);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.items, Has.Count.EqualTo(1));
            Assert.That(result.Value.items[0].Id, Is.EqualTo(vehiculo.Id));
            Assert.That(result.Value.count, Is.EqualTo(3));
            Assert.That(result.Value.totalPages, Is.EqualTo(3));
            Assert.That(result.Value.HasPreviousPage, Is.True);
            Assert.That(result.Value.HasNextPage, Is.True);
        });
    }

    [Test]
    public async Task UpdateEstadoAsync_CuandoVehiculoNoExiste_DevuelveFallo()
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.UpdateEstado(VehiculoId, EstadoEnum.EnAlquiler);

        Assert.That(result.IsFailure, Is.True);
    }

    [TestCase(EstadoEnum.Disponible)]
    [TestCase(EstadoEnum.Reservado)]
    [TestCase(EstadoEnum.EnAlquiler)]
    [TestCase(EstadoEnum.Retirado)]
    public async Task UpdateEstadoAsync_ConParteAbiertoYEstadoRestringido_DevuelveFallo(
        EstadoEnum nuevoEstado)
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearVehiculo());
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.UpdateEstado(VehiculoId, nuevoEstado);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.UpdateEstado(
                It.IsAny<string>(), It.IsAny<EstadoEnum>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestCase(EstadoEnum.Disponible)]
    [TestCase(EstadoEnum.EnMantenimiento)]
    [TestCase(EstadoEnum.Retirado)]
    public async Task UpdateEstadoAsync_ConReservaActivaYEstadoRestringido_DevuelveFallo(
        EstadoEnum nuevoEstado)
    {
        var vehiculo = CrearVehiculo();
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _reservaRepositoryMock.Setup(x => x.ExistenReservasActivasAsync(
                vehiculo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.UpdateEstado(VehiculoId, nuevoEstado);

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.UpdateEstado(
                It.IsAny<string>(), It.IsAny<EstadoEnum>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateEstadoAsync_CuandoRepositorioNoEncuentraVehiculo_DevuelveFallo()
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearVehiculo());
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repositoryMock.Setup(x => x.UpdateEstado(
                VehiculoId, EstadoEnum.EnAlquiler, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.UpdateEstado(VehiculoId, EstadoEnum.EnAlquiler);

        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task UpdateEstadoAsync_SinRestricciones_ActualizaYDevuelveVehiculo()
    {
        var vehiculo = CrearVehiculo();
        vehiculo.Estado = EstadoEnum.EnAlquiler;
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearVehiculo());
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repositoryMock.Setup(x => x.UpdateEstado(
                VehiculoId, EstadoEnum.EnAlquiler, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);

        var result = await _service.UpdateEstado(VehiculoId, EstadoEnum.EnAlquiler);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Estado, Is.EqualTo(EstadoEnum.EnAlquiler));
    }

    private static VehiculoCreateDto CrearCreateDto(string matricula) => new()
    {
        Matricula = matricula,
        MarcaId = 1,
        Modelo = "Corolla",
        Acriss = "CDMR",
        Categoria = CategoriaEnum.Sedan,
        ConcesionarioId = 1,
        Color = "Rojo",
        Combustible = CombustibleEnum.Gasolina,
        Maletero = 450,
        NumeroPlazas = 5,
        Autonomia = 700,
        Estado = EstadoEnum.Disponible,
        PrecioPorDia = 50,
        UltimaRevision = DateTime.UtcNow,
        Activo = true
    };

    private static VehiculoUpdateDto CrearUpdateDto(string matricula) => new()
    {
        Matricula = matricula,
        MarcaId = 1,
        Modelo = "Corolla",
        Acriss = "CDMR",
        Categoria = CategoriaEnum.Sedan,
        ConcesionarioId = 1,
        Color = "Azul",
        Combustible = CombustibleEnum.Gasolina,
        Maletero = 450,
        NumeroPlazas = 5,
        Autonomia = 700,
        Imagenes = 1,
        Estado = EstadoEnum.Disponible,
        PrecioPorDia = 55,
        UltimaRevision = DateTime.UtcNow,
        Activo = true
    };

    private Vehiculo ConfigurarVehiculoParaBaja()
    {
        var vehiculo = CrearVehiculo();
        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);
        return vehiculo;
    }

    private void ConfigurarSinRestriccionesDeBaja()
    {
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _reservaRepositoryMock.Setup(x => x.ExistenReservasActivasAsync(
                It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
    }

    private static Vehiculo CrearVehiculo(
        string id = VehiculoId,
        string matricula = "1234ABC") => new()
    {
        Id = id,
        Matricula = matricula,
        Modelo = "Corolla",
        Acriss = "CDMR",
        categoria = CategoriaEnum.Sedan,
        Concesionario_id = 1,
        precioPorDia = 50,
        Color = "Rojo",
        Combustible = CombustibleEnum.Gasolina,
        Maletero = 450,
        NumeroPlazas = 5,
        Autonomia = 700,
        AlbumId = 1,
        Album = new(),
        Estado = EstadoEnum.Disponible,
        UltimaRevision = DateTime.UtcNow,
        Activo = true,
        MarcaId = 1,
        Marca = new Marca
        {
            Id = 1,
            Nombre = "Toyota",
            Wb = "https://toyota.com",
            Pais = "Japon"
        }
    };
}
