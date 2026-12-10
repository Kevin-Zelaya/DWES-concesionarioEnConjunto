using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;

[TestFixture]
public class DisponibilidadServiceTests
{
    private Mock<IVehiculosRepository> _vehiculoRepositoryMock = null!;
    private Mock<IReservaRepository> _reservaRepositoryMock = null!;
    private DisponibilidadService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _vehiculoRepositoryMock = new Mock<IVehiculosRepository>();
        _reservaRepositoryMock = new Mock<IReservaRepository>();

        _service = new DisponibilidadService(
            _vehiculoRepositoryMock.Object,
            _reservaRepositoryMock.Object);
    }


    [Test]
    public async Task EstaDisponibleAsync_WhenVehicleDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        const string vehiculoId = "vehiculo-1";

        _vehiculoRepositoryMock
            .Setup(r => r.GetByIdAsync(vehiculoId))
            .ReturnsAsync((Vehiculo?)null);

        // Act
        var result = await _service.EstaDisponibleAsync(
            vehiculoId,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _vehiculoRepositoryMock.Verify(
            r => r.GetByIdAsync(vehiculoId),
            Times.Once);

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task EstaDisponibleAsync_WhenVehicleHasNoOverlappingReservation_ReturnsVehicle()
    {
        // Arrange
        const string vehiculoId = "vehiculo-1";
        var vehiculo = CrearVehiculoValido(vehiculoId);

        _vehiculoRepositoryMock
            .Setup(r => r.GetByIdAsync(vehiculoId))
            .ReturnsAsync(vehiculo);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                vehiculoId,
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.EstaDisponibleAsync(
            vehiculoId,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(vehiculo));

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                vehiculoId,
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task EstaDisponibleAsync_WhenVehicleHasOverlappingReservation_ReturnsUnavailable()
    {
        // Arrange
        const string vehiculoId = "vehiculo-1";
        var vehiculo = CrearVehiculoValido(vehiculoId);

        _vehiculoRepositoryMock
            .Setup(r => r.GetByIdAsync(vehiculoId))
            .ReturnsAsync(vehiculo);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                vehiculoId,
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.EstaDisponibleAsync(
            vehiculoId,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task EstaDisponibleAsync_WhenExcludingReservation_PassesReservationIdToRepository()
    {
        // Arrange
        const string vehiculoId = "vehiculo-1";
        const long reservaId = 25;

        var vehiculo = CrearVehiculoValido(vehiculoId);

        _vehiculoRepositoryMock
            .Setup(r => r.GetByIdAsync(vehiculoId))
            .ReturnsAsync(vehiculo);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                vehiculoId,
                FechaRecogida,
                FechaDevolucion,
                reservaId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.EstaDisponibleAsync(
            vehiculoId,
            FechaRecogida,
            FechaDevolucion,
            reservaId);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                vehiculoId,
                FechaRecogida,
                FechaDevolucion,
                reservaId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Test]
    public async Task GetDisponibilidadPorMatriculaAsync_WhenVehicleDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        const string matricula = "1234ABC";

        _vehiculoRepositoryMock
            .Setup(r => r.GetByMatriculaAsync(matricula))
            .ReturnsAsync((Vehiculo?)null);

        // Act
        var result = await _service.GetDisponibilidadPorMatriculaAsync(
            matricula,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetDisponibilidadPorMatriculaAsync_WhenVehicleIsAvailable_ReturnsVehicle()
    {
        // Arrange
        const string matricula = "1234ABC";
        var vehiculo = CrearVehiculoValido("vehiculo-1");

        _vehiculoRepositoryMock
            .Setup(r => r.GetByMatriculaAsync(matricula))
            .ReturnsAsync(vehiculo);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                vehiculo.Id,
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.GetDisponibilidadPorMatriculaAsync(
            matricula,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(vehiculo));

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                vehiculo.Id,
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetDisponibilidadPorMatriculaAsync_WhenVehicleHasOverlappingReservation_ReturnsUnavailable()
    {
        // Arrange
        const string matricula = "1234ABC";
        var vehiculo = CrearVehiculoValido("vehiculo-1");

        _vehiculoRepositoryMock
            .Setup(r => r.GetByMatriculaAsync(matricula))
            .ReturnsAsync(vehiculo);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                vehiculo.Id,
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.GetDisponibilidadPorMatriculaAsync(
            matricula,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsFailure, Is.True);
    }


    [Test]
    public async Task GetVehiculosDisponiblesPorCategoriaAsync_WhenAllVehiclesAreAvailable_ReturnsAllVehicles()
    {
        // Arrange
        var vehiculos = new List<Vehiculo>
        {
            CrearVehiculoValido("vehiculo-1"),
            CrearVehiculoValido("vehiculo-2")
        };

        _vehiculoRepositoryMock
            .Setup(r => r.GetByCategoriaAsync(
                It.IsAny<CategoriaEnum>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculos);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _service.GetVehiculosDisponiblesPorCategoriaAsync(
            default,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(2));

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Test]
    public async Task GetVehiculosDisponiblesPorCategoriaAsync_WhenSomeVehiclesAreUnavailable_ReturnsOnlyAvailableVehicles()
    {
        // Arrange
        var vehiculoDisponible = CrearVehiculoValido("vehiculo-1");
        var vehiculoNoDisponible = CrearVehiculoValido("vehiculo-2");

        var vehiculos = new List<Vehiculo>
        {
            vehiculoDisponible,
            vehiculoNoDisponible
        };

        _vehiculoRepositoryMock
            .Setup(r => r.GetByCategoriaAsync(
                It.IsAny<CategoriaEnum>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(vehiculos);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                "vehiculo-1",
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _reservaRepositoryMock
            .Setup(r => r.ExistsReservaSolapadaAsync(
                "vehiculo-2",
                FechaRecogida,
                FechaDevolucion,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.GetVehiculosDisponiblesPorCategoriaAsync(
            default,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Has.Count.EqualTo(1));
        Assert.That(result.Value[0], Is.SameAs(vehiculoDisponible));
    }

    [Test]
    public async Task GetVehiculosDisponiblesPorCategoriaAsync_WhenNoVehiclesExist_ReturnsEmptyList()
    {
        // Arrange
        _vehiculoRepositoryMock
            .Setup(r => r.GetByCategoriaAsync(
                It.IsAny<CategoriaEnum>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Vehiculo>());

        // Act
        var result = await _service.GetVehiculosDisponiblesPorCategoriaAsync(
            default,
            FechaRecogida,
            FechaDevolucion);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.Empty);

        _reservaRepositoryMock.Verify(
            r => r.ExistsReservaSolapadaAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }


    private static readonly DateTime FechaRecogida =
        new(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime FechaDevolucion =
        new(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

    private static Vehiculo CrearVehiculoValido(string id)
    {
        return new Vehiculo
        {
            Id = id
        };
    }

}