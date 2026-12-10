using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
using APIAlquilerVehiculos.Repositories.Taller;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Vehiculo;
using Moq;

namespace APIAlquilerVehiculos.Test.Services.Test.Vehiculos;

/// <summary>
/// Tests que completan la cobertura de <see cref="VehiculoService"/>:
/// validaciones de fechas de GetByMatriculaAsync y el camino "feliz" de UpdateAsync.
/// Se dejan en un archivo aparte para no tocar los tests ya existentes del equipo.
/// </summary>
[TestFixture]
public class VehiculoServiceCoberturaTests
{
    private const string VehiculoId = "ABCDEFGHIJK";
    private Mock<ICache> _cacheMock = null!;
    private Mock<IVehiculosRepository> _repositoryMock = null!;
    private VehiculoService _service = null!;

    [SetUp]
    public void Setup()
    {
        _cacheMock = new Mock<ICache>();
        _repositoryMock = new Mock<IVehiculosRepository>();

        _service = new VehiculoService(
            _cacheMock.Object,
            _repositoryMock.Object,
            new Mock<IParteRepository>().Object,
            new Mock<IReservaRepository>().Object,
            new Mock<IImagenRepository>().Object);
    }

    // ---------------- GetByMatriculaAsync: validaciones de fechas ----------------

    [Test]
    public async Task GetByMatriculaAsync_ConDevolucionAnteriorARecogida_DevuelveConflicto()
    {
        // Arrange: la devolución es un día ANTES que la recogida
        var inicio = DateTime.Now.AddDays(5);

        // Act
        var result = await _service.GetByMatriculaAsync("1234ABC", inicio, final: inicio.AddDays(-1));

        // Assert: falla antes de consultar caché o repositorio
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("devolución"));
        _repositoryMock.Verify(x => x.GetByMatriculaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GetByMatriculaAsync_ConMasDe30Dias_DevuelveConflicto()
    {
        // Arrange: 31 días de alquiler supera el máximo permitido
        var inicio = DateTime.Now.AddDays(5);

        // Act
        var result = await _service.GetByMatriculaAsync("1234ABC", inicio, final: inicio.AddDays(31));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("30 dias"));
    }

    // ---------------- UpdateAsync: camino de éxito ----------------

    /// <summary>
    /// BUG de producción documentado: <c>VehiculoMapper.ToVehiculo(VehiculoUpdateDto)</c> no asigna
    /// <c>Album</c>, y <c>ToResponseDto</c> lee <c>vehiculo.Album.Imagenes</c>. Por eso, aunque el
    /// vehículo SÍ se actualiza en el repositorio y en la caché, el método acaba lanzando
    /// <see cref="NullReferenceException"/> al construir la respuesta.
    /// (Es el motivo por el que el test equivalente de VehiculosService.Test.cs está comentado.)
    /// </summary>
    [Test]
    public void UpdateAsync_ConDtoCompleto_ActualizaPeroFallaAlMapearRespuesta()
    {
        // Arrange: dto con todos los campos rellenos → ningún "??=" usa el valor existente
        var existente = CrearVehiculo();
        var dto = CrearUpdateDto("9876XYZ");
        ConfigurarUpdate(existente, dto.Matricula!);

        // Act + Assert: lanza NRE (bug), pero antes ha guardado en repositorio y caché
        Assert.ThrowsAsync<NullReferenceException>(() => _service.UpdateAsync(VehiculoId, dto));

        _repositoryMock.Verify(x => x.UpdateAsync(
                It.Is<Vehiculo>(v => v.Id == VehiculoId
                                     && v.Matricula == "9876XYZ"
                                     && v.Estado == existente.Estado   // el estado NO se cambia en un update
                                     && v.AlbumId == existente.AlbumId),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _cacheMock.Verify(x => x.SetAsync(VehiculoId, It.IsAny<Vehiculo>(), null), Times.Once);
    }

    [Test]
    public void UpdateAsync_ConDtoVacio_RellenaLosCamposConLosDelVehiculoExistente()
    {
        // Arrange: dto con todo a null → cada "??=" toma el valor del vehículo existente.
        // Modelo no se rellena en el servicio, así que lo damos nosotros (si no, el mapper fallaría antes).
        var existente = CrearVehiculo();
        var dto = new VehiculoUpdateDto
        {
            Matricula = null, Modelo = "Yaris", Acriss = null, Color = null,
            MarcaId = null, Categoria = null, ConcesionarioId = null, Combustible = null,
            Maletero = null, NumeroPlazas = null, Autonomia = null, PrecioPorDia = null,
            UltimaRevision = null, Activo = null, Estado = EstadoEnum.Retirado
        };
        // Con Matricula null, el servicio busca duplicados con null! → devolvemos null (no hay duplicado)
        ConfigurarUpdate(existente, null);

        // Act + Assert: mismo bug de mapeo final (ver test anterior)
        Assert.ThrowsAsync<NullReferenceException>(() => _service.UpdateAsync(VehiculoId, dto));

        _repositoryMock.Verify(x => x.UpdateAsync(
                It.Is<Vehiculo>(v => v.Matricula == existente.Matricula
                                     && v.Color == existente.Color
                                     && v.precioPorDia == existente.precioPorDia
                                     && v.MarcaId == existente.MarcaId
                                     && v.Estado == EstadoEnum.Disponible), // se ignora el Retirado del dto
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // ---------------- BorrarImagen ----------------

    [Test]
    public async Task BorrarImagen_CuandoVehiculoNoExiste_DevuelveNotFound()
    {
        // Arrange: el repositorio no encuentra el vehículo
        _repositoryMock
            .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);

        // Act
        var result = await _service.BorrarImagen(VehiculoId, Guid.NewGuid());

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
    }

    // ---------------- Helpers ----------------

    private void ConfigurarUpdate(Vehiculo existente, string? matricula)
    {
        _repositoryMock
            .Setup(x => x.GetByMatriculaAsync(matricula!, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo?)null);
        _repositoryMock
            .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existente);
        _repositoryMock
            .Setup(x => x.UpdateAsync(It.IsAny<Vehiculo>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Vehiculo v, CancellationToken _) => v);
    }

    private static VehiculoUpdateDto CrearUpdateDto(string matricula) => new()
    {
        Matricula = matricula, MarcaId = 1, Modelo = "Corolla", Acriss = "CDMR",
        Categoria = CategoriaEnum.Sedan, ConcesionarioId = 1, Color = "Azul",
        Combustible = CombustibleEnum.Gasolina, Maletero = 450, NumeroPlazas = 5,
        Autonomia = 700, Imagenes = 1, Estado = EstadoEnum.Disponible, PrecioPorDia = 55,
        UltimaRevision = DateTime.UtcNow, Activo = true
    };

    private static Vehiculo CrearVehiculo() => new()
    {
        Id = VehiculoId, Matricula = "1234ABC", Modelo = "Corolla", Acriss = "CDMR",
        categoria = CategoriaEnum.Sedan, Concesionario_id = 1, precioPorDia = 50, Color = "Rojo",
        Combustible = CombustibleEnum.Gasolina, Maletero = 450, NumeroPlazas = 5, Autonomia = 700,
        AlbumId = 7, Album = new(), Estado = EstadoEnum.Disponible, UltimaRevision = DateTime.UtcNow,
        Activo = true, MarcaId = 1
    };
}
