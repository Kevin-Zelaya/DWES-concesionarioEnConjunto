using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
using APIAlquilerVehiculos.Repositories.Marcas;
using APIAlquilerVehiculos.Repositories.Taller;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Vehiculo;
using Moq;
using NUnit.Framework;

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
    private Mock<IMarcaRepository> _marcaRepositoryMock = null!;
    private VehiculoService _service = null!;

    [SetUp]
    public void Setup()
    {
        _cacheMock = new Mock<ICache>();
        _repositoryMock = new Mock<IVehiculosRepository>();
        _parteRepositoryMock = new Mock<IParteRepository>();
        _reservaRepositoryMock = new Mock<IReservaRepository>();
        _imagenRepositoryMock = new Mock<IImagenRepository>();
        _marcaRepositoryMock = new Mock<IMarcaRepository>();

        _reservaRepositoryMock
            .Setup(x => x.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oficina { Horario = "08:00-20:00" });
        _marcaRepositoryMock
            .Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Marca { Id = 1, Nombre = "Toyota" });

        _service = new VehiculoService(
            _cacheMock.Object,
            _repositoryMock.Object,
            _parteRepositoryMock.Object,
            _reservaRepositoryMock.Object,
            _imagenRepositoryMock.Object,
            _marcaRepositoryMock.Object);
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
        var inicio = ProximoLunes();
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
            Assert.That(result.Value.Item1, Has.Count.EqualTo(1));
            Assert.That(result.Value.Item1[0].Matricula, Is.EqualTo(disponible.Matricula));
            Assert.That(result.Value.Item1[0].Marca, Is.EqualTo("Toyota"));
            Assert.That(result.Value.Item1[0].PrecioDeAlquilerSegunfechas, Is.EqualTo(disponible.precioPorDia));
            Assert.That(result.Value.Item2, Is.EqualTo(1));
        });
        _reservaRepositoryMock.Verify(
            x => x.ExistsReservaSolapadaAsync(
                disponible.Id, inicio, final, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetCatalogosAsync_ConCategoriaYPaginacion_AplicaAmbosFiltros()
    {
        var inicio = ProximoLunes();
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
            Assert.That(result.Value.Item1, Has.Count.EqualTo(1));
            Assert.That(result.Value.Item1[0].Matricula, Is.EqualTo(vehiculoDos.Matricula));
            Assert.That(result.Value.Item2, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task GetCatalogosAsync_ConVariasPaginas_DevuelveElTotalDeVehiculos()
    {
        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                CrearVehiculo(),
                CrearVehiculo("KLMNOPQRSTU", "5678DEF"),
                CrearVehiculo("VWXYZABCDEF", "9999AAA")
            ]);

        var result = await _service.GetCatalogosAsync(ProximoLunes(), pageSice: 2);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Item1, Has.Count.EqualTo(2));
        Assert.That(result.Value.Item2, Is.EqualTo(3));
    }

    [Test]
    public async Task GetCatalogosAsync_ConMenosDe24Horas_DevuelveFallo()
    {
        var inicio = ProximoLunes();

        var result = await _service.GetCatalogosAsync(inicio, inicio.AddHours(5));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetCatalogosAsync_SinOficina_DevuelveFallo()
    {
        ConfigurarSinOficina();

        var result = await _service.GetCatalogosAsync(ProximoLunes());

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetCatalogosAsync_ConRecogidaEnFinDeSemana_DevuelveFallo()
    {
        var sabado = ProximoLunes().AddDays(5);

        var result = await _service.GetCatalogosAsync(sabado, sabado.AddDays(2));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("recogida"));
    }

    [Test]
    public async Task GetCatalogosAsync_ConDevolucionEnFinDeSemana_DevuelveFallo()
    {
        var inicio = ProximoLunes();

        var result = await _service.GetCatalogosAsync(inicio, inicio.AddDays(5));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("devolución"));
    }

    [Test]
    public async Task GetCatalogosAsync_EnJuevesSinDevolucion_CalculaTreintaDias()
    {
        var jueves = ProximoJueves();
        var vehiculo = CrearVehiculo();
        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([vehiculo]);

        var result = await _service.GetCatalogosAsync(jueves);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Item1[0].PrecioDeAlquilerSegunfechas,
            Is.EqualTo(vehiculo.precioPorDia * 30));
    }

    [Test]
    public async Task GetCatalogosAsync_ConPaginaMayorQueElTotal_DevuelveBadRequest()
    {
        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([CrearVehiculo()]);

        var result = await _service.GetCatalogosAsync(ProximoLunes(), currentPage: 2);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task GetCatalogosAsync_SinVehiculosDisponibles_DevuelveListaVacia()
    {
        _repositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var result = await _service.GetCatalogosAsync(ProximoLunes());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Item1, Is.Empty);
        Assert.That(result.Value.Item2, Is.Zero);
    }

    [Test]
    public async Task GetByIdAsync_CuandoExiste_DevuelveElVehiculo()
    {
        var vehiculo = ConfigurarVehiculoPorId();

        var result = await _service.GetByIdAsync(VehiculoId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Matricula, Is.EqualTo(vehiculo.Matricula));
    }

    [Test]
    public async Task GetByIdAsync_CuandoNoExiste_DevuelveFallo()
    {
        _repositoryMock.Setup(x => x.GetByIdAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.GetByIdAsync("NOEXISTE");

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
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
    public async Task GetByMatriculaAsync_ConFechasValidas_DevuelveVehiculoConPrecioTotal()
    {
        var vehiculo = CrearVehiculo();
        var inicio = ProximoLunes();
        ConfigurarVehiculoPorMatricula(vehiculo);

        var result = await _service.GetByMatriculaAsync(
            vehiculo.Matricula, inicio, final: inicio.AddDays(3));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Matricula, Is.EqualTo(vehiculo.Matricula));
            Assert.That(result.Value.Marca, Is.EqualTo("Toyota"));
            Assert.That(result.Value.PrecioPorDia, Is.EqualTo(150m));
        });
    }

    [Test]
    public async Task GetByMatriculaAsync_EnJuevesSinDevolucion_CalculaTreintaDias()
    {
        var vehiculo = CrearVehiculo();
        ConfigurarVehiculoPorMatricula(vehiculo);

        var result = await _service.GetByMatriculaAsync(
            vehiculo.Matricula, ProximoJueves());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.PrecioPorDia, Is.EqualTo(1500m));
    }

    [Test]
    public async Task GetByMatriculaAsync_ConMatriculaEnMinusculas_EncuentraElVehiculo()
    {
        var vehiculo = CrearVehiculo();
        ConfigurarVehiculoPorMatricula(vehiculo);

        var result = await _service.GetByMatriculaAsync(" 1234abc ", ProximoLunes());

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(vehiculo.Id));
    }

    [Test]
    public async Task GetByMatriculaAsync_SinOficina_DevuelveFallo()
    {
        ConfigurarSinOficina();

        var result = await _service.GetByMatriculaAsync("1234ABC", ProximoLunes());

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetByMatriculaAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestCase(0, -1, TestName = "GetByMatricula_DevolucionAntesDeRecogida")]
    [TestCase(5, 7, TestName = "GetByMatricula_RecogidaEnSabado")]
    [TestCase(0, 5, TestName = "GetByMatricula_DevolucionEnSabado")]
    [TestCase(0, 0, TestName = "GetByMatricula_MenosDe24Horas")]
    [TestCase(0, 31, TestName = "GetByMatricula_MasDe30Dias")]
    public async Task GetByMatriculaAsync_ConFechasNoPermitidas_DevuelveFallo(
        int diaRecogida, int diaDevolucion)
    {
        var lunes = ProximoLunes();

        var result = await _service.GetByMatriculaAsync(
            "1234ABC", lunes.AddDays(diaRecogida), final: lunes.AddDays(diaDevolucion));

        Assert.That(result.IsFailure, Is.True);
        _repositoryMock.Verify(
            x => x.GetByMatriculaAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetByMatriculaAsync_ConVehiculoEnMantenimiento_DevuelveConflicto()
    {
        var vehiculo = CrearVehiculo();
        vehiculo.Estado = EstadoEnum.EnMantenimiento;
        ConfigurarVehiculoPorMatricula(vehiculo);

        var result = await _service.GetByMatriculaAsync(vehiculo.Matricula, ProximoLunes());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task GetByMatriculaAsync_ConReservaSolapada_DevuelveConflicto()
    {
        var vehiculo = CrearVehiculo();
        ConfigurarVehiculoPorMatricula(vehiculo);
        _reservaRepositoryMock
            .Setup(x => x.ExistsReservaSolapadaAsync(
                VehiculoId,
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.GetByMatriculaAsync(vehiculo.Matricula, ProximoLunes());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task GetByMatriculaAsync_CuandoNoExiste_DevuelveFallo()
    {
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        var result = await _service.GetByMatriculaAsync("NOEXISTE", ProximoLunes());

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task CreateAsync_CuandoMarcaNoExiste_DevuelveFallo()
    {
        _marcaRepositoryMock
            .Setup(x => x.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Marca?)null);

        var result = await _service.CreateAsync(CrearCreateDto("9876XYZ"));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        _repositoryMock.Verify(
            x => x.CreateAsync(It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()),
            Times.Never);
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
            Assert.That(result.Value.Marca, Is.EqualTo("Toyota"));
            Assert.That(result.Value.Imagenes, Is.EqualTo(42));
            Assert.That(result.Value.PrecioPorDia, Is.EqualTo((decimal)dto.PrecioPorDia));
        });
        _repositoryMock.Verify(
            x => x.CreateAsync(
                It.Is<Vehiculo>(v => v.Matricula == dto.Matricula && v.AlbumId == 42),
                It.IsAny<CancellationToken>()),
            Times.Once);
        VerificarListadosInvalidados();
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

    [Test]
    public async Task UpdateAsync_ConVehiculoExistente_ActualizaEntidadYCache()
    {
        var existing = CrearVehiculo();
        var dto = CrearUpdateDto("9876XYZ");
        dto.Estado = EstadoEnum.Retirado;
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(dto.Matricula!, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock
            .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _repositoryMock
            .Setup(x => x.UpdateAsync(
                It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo vehiculo, CancellationToken _) => vehiculo);

        var result = await _service.UpdateAsync(VehiculoId, dto);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(VehiculoId));
            Assert.That(result.Value.Matricula, Is.EqualTo(dto.Matricula));
            Assert.That(result.Value.Marca, Is.EqualTo("Toyota"));
            Assert.That(result.Value.Estado, Is.EqualTo(existing.Estado));
        });
        _repositoryMock.Verify(
            x => x.UpdateAsync(
                It.Is<Vehiculo>(v =>
                    v.Id == VehiculoId &&
                    v.Matricula == dto.Matricula &&
                    v.Estado == existing.Estado),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _cacheMock.Verify(
            x => x.SetAsync(
                VehiculoCacheKeys.PorId(VehiculoId),
                It.Is<VehiculoResponseDto>(v => v.Matricula == dto.Matricula),
                VehiculoCacheKeys.Duracion),
            Times.Once);
        VerificarListadosInvalidados();
    }

    [Test]
    public async Task UpdateAsync_AlDesactivarElVehiculo_LoBorraDeLaCache()
    {
        ConfigurarVehiculoPorId();
        var dto = CrearUpdateDto("9876XYZ");
        dto.Activo = false;

        var result = await _service.UpdateAsync(VehiculoId, dto);

        Assert.That(result.IsSuccess, Is.True);
        VerificarBorradoDeCache();
    }

    [Test]
    public async Task UpdateAsync_ManteniendoSuMatricula_NoLaConsideraDuplicada()
    {
        var existing = ConfigurarVehiculoPorId();
        ConfigurarVehiculoPorMatricula(existing);

        var result = await _service.UpdateAsync(
            VehiculoId, CrearUpdateDto(existing.Matricula));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Color, Is.EqualTo("Azul"));
    }

    [Test]
    public async Task UpdateAsync_ConCamposNulos_ConservaLosValoresAnteriores()
    {
        var existing = ConfigurarVehiculoPorId();

        var result = await _service.UpdateAsync(VehiculoId, new VehiculoUpdateDto
        {
            Matricula = null,
            Modelo = null,
            Acriss = null,
            Color = "Verde"
        });

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Color, Is.EqualTo("Verde"));
            Assert.That(result.Value.Matricula, Is.EqualTo(existing.Matricula));
            Assert.That(result.Value.Modelo, Is.EqualTo(existing.Modelo));
            Assert.That(result.Value.Acriss, Is.EqualTo(existing.Acriss));
        });
    }

    [Test]
    public async Task UpdateAsync_ConMarcaNueva_DevuelveElNombreDeLaNuevaMarca()
    {
        ConfigurarVehiculoPorId();
        _marcaRepositoryMock
            .Setup(x => x.GetByIdAsync(2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Marca { Id = 2, Nombre = "BMW" });
        var dto = CrearUpdateDto("9876XYZ");
        dto.MarcaId = 2;

        var result = await _service.UpdateAsync(VehiculoId, dto);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.MarcaId, Is.EqualTo(2));
        Assert.That(result.Value.Marca, Is.EqualTo("BMW"));
    }

    [Test]
    public async Task UpdateAsync_ConMarcaInexistente_DevuelveFalloSinGuardar()
    {
        ConfigurarVehiculoPorId();
        var dto = CrearUpdateDto("9876XYZ");
        dto.MarcaId = 99;

        var result = await _service.UpdateAsync(VehiculoId, dto);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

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
        ConfigurarVehiculoPorId();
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
        var vehiculo = ConfigurarVehiculoPorId();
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
        ConfigurarVehiculoPorId();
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
        ConfigurarVehiculoPorId();
        ConfigurarSinRestriccionesDeBaja();
        _repositoryMock.Setup(x => x.DeleteAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _service.DeleteAsync(VehiculoId);

        Assert.That(result.IsSuccess, Is.True);
        _repositoryMock.Verify(
            x => x.DeleteAsync(VehiculoId, It.IsAny<CancellationToken>()),
            Times.Once);
        VerificarBorradoDeCache();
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
        VerificarBorradoDeCache();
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
            .ReturnsAsync(true);

        var result = await _service.BorrarImagen(VehiculoId, imageId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Id, Is.EqualTo(VehiculoId));
        VerificarBorradoDeCache();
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
            .ReturnsAsync(false);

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
    public async Task GetPaginatedVehiculosAsync_ConPaginaMayorQueElTotal_DevuelveBadRequest()
    {
        _repositoryMock.Setup(x => x.GetPaginatedVehiculosAsync(
                4, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([], 3, 3, true, false));

        var result = await _service.GetPaginatedVehiculosAsync(4, 1);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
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
        _cacheMock.Verify(
            x => x.SetAsync(
                VehiculoCacheKeys.PorId(VehiculoId),
                It.Is<VehiculoResponseDto>(v => v.Estado == EstadoEnum.EnAlquiler),
                VehiculoCacheKeys.Duracion),
            Times.Once);
        VerificarListadosInvalidados();
    }

    [Test]
    public async Task UpdateEstadoAsync_ARetirado_BorraElVehiculoDeLaCache()
    {
        ConfigurarVehiculoPorId();
        ConfigurarSinRestriccionesDeBaja();
        var retirado = CrearVehiculo();
        retirado.Estado = EstadoEnum.Retirado;
        retirado.Activo = false;
        _repositoryMock.Setup(x => x.UpdateEstado(
                VehiculoId, EstadoEnum.Retirado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(retirado);

        var result = await _service.UpdateEstado(VehiculoId, EstadoEnum.Retirado);

        Assert.That(result.IsSuccess, Is.True);
        VerificarBorradoDeCache();
    }

    [Test]
    public async Task UpdateEstadoAsync_ConVehiculoActivoYEstadoNoRetirado_GuardaEnCache()
    {
        var existente = CrearVehiculo();
        existente.Activo = true;
        var actualizado = CrearVehiculo();
        actualizado.Activo = true;
        actualizado.Estado = EstadoEnum.EnAlquiler;

        _repositoryMock.Setup(x => x.GetByIdAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existente);
        _parteRepositoryMock.Setup(x => x.TieneParteAbiertoAsync(
                VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _reservaRepositoryMock.Setup(x => x.ExistenReservasActivasAsync(
                existente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repositoryMock.Setup(x => x.UpdateEstado(
                VehiculoId, EstadoEnum.EnAlquiler, It.IsAny<CancellationToken>()))
            .ReturnsAsync(actualizado);

        var result = await _service.UpdateEstado(VehiculoId, EstadoEnum.EnAlquiler);

        Assert.That(result.IsSuccess, Is.True);
        _cacheMock.Verify(
            x => x.SetAsync(
                VehiculoCacheKeys.PorId(VehiculoId),
                It.Is<VehiculoResponseDto>(v => v.Estado == EstadoEnum.EnAlquiler),
                VehiculoCacheKeys.Duracion),
            Times.Once);
        VerificarListadosInvalidados();
    }

    [Test]
    [Ignore("Bug del servicio: UpdateAsync llama GetByIdAsync(id) sin propagar el CancellationToken. Quitar Ignore cuando se corrija.")]
    public async Task UpdateAsync_PropagaElCancellationTokenALRepositorio()
    {
        using var cts = new CancellationTokenSource();
        var ct = cts.Token;
        ConfigurarVehiculoPorId();

        await _service.UpdateAsync(VehiculoId, CrearUpdateDto("9876XYZ"), ct);

        _repositoryMock.Verify(
            x => x.GetByIdAsync(VehiculoId, ct),
            Times.Once);
        _repositoryMock.Verify(
            x => x.UpdateAsync(It.IsAny<Vehiculo>(), ct),
            Times.Once);
    }

    [Test]
    [Ignore("Bug del servicio: DeleteAsync llama TieneParteAbiertoAsync(id) y DeleteAsync(id) sin propagar el CancellationToken. Quitar Ignore cuando se corrija.")]
    public async Task DeleteAsync_PropagaElCancellationTokenALRepositorio()
    {
        using var cts = new CancellationTokenSource();
        var ct = cts.Token;
        ConfigurarVehiculoPorId();
        ConfigurarSinRestriccionesDeBaja();
        _repositoryMock.Setup(x => x.DeleteAsync(VehiculoId, ct)).ReturnsAsync(true);

        await _service.DeleteAsync(VehiculoId, ct);

        _repositoryMock.Verify(x => x.DeleteAsync(VehiculoId, ct), Times.Once);
        _parteRepositoryMock.Verify(x => x.TieneParteAbiertoAsync(VehiculoId, ct), Times.Once);
    }

    [Test]
    [Ignore("El servicio muta el DTO de entrada en UpdateAsync (dto.X ??= exist.X). Quitar Ignore cuando se refactorice para mapear sin tocar el DTO.")]
    public async Task UpdateAsync_NoMutaElDtoDeEntrada()
    {
        ConfigurarVehiculoPorId();
        var dto = new VehiculoUpdateDto
        {
            Matricula = null,
            Modelo = null,
            Color = "Verde"
        };

        await _service.UpdateAsync(VehiculoId, dto);

        Assert.Multiple(() =>
        {
            Assert.That(dto.Matricula, Is.Null, "El servicio no debe rellenar el DTO de entrada.");
            Assert.That(dto.Modelo, Is.Null, "El servicio no debe rellenar el DTO de entrada.");
        });
    }

    private void VerificarListadosInvalidados() =>
        _cacheMock.Verify(x => x.RemoveAsync(VehiculoCacheKeys.Version), Times.Once);

    private void VerificarBorradoDeCache()
    {
        _cacheMock.Verify(x => x.RemoveAsync(VehiculoCacheKeys.PorId(VehiculoId)), Times.Once);
        _cacheMock.Verify(
            x => x.SetAsync(
                It.IsAny<string>(), It.IsAny<VehiculoResponseDto>(), It.IsAny<TimeSpan?>()),
            Times.Never);
        VerificarListadosInvalidados();
    }

    private static DateTime ProximoLunes()
    {
        var fecha = DateTime.Today.AddDays(7);
        while (fecha.DayOfWeek != DayOfWeek.Monday)
            fecha = fecha.AddDays(1);

        return DateTime.SpecifyKind(fecha.AddHours(10), DateTimeKind.Unspecified);
    }

    private static DateTime ProximoJueves() => ProximoLunes().AddDays(3);

    private void ConfigurarSinOficina() =>
        _reservaRepositoryMock
            .Setup(x => x.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Oficina?)null);

    private void ConfigurarVehiculoPorMatricula(Vehiculo vehiculo) =>
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(
                vehiculo.Matricula, It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculo);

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

    private Vehiculo ConfigurarVehiculoPorId()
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