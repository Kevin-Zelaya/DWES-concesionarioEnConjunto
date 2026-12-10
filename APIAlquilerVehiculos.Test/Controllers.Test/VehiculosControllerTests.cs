using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Controllers;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Services.Vehiculo;
using APIAlquilerVehiculos.storage;
using CSharpFunctionalExtensions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Controllers.Test;

/// <summary>
/// Comprueba el cache-aside del controlador de vehículos.
/// </summary>
[TestFixture]
public class VehiculosControllerTests
{
    private const string VehiculoId = "ABCDEFGHIJK";
    private Mock<IVehiculoService> _serviceMock = null!;
    private Mock<ICache> _cacheMock = null!;
    private VehiculosController _controller = null!;

    [SetUp]
    public void Setup()
    {
        _serviceMock = new Mock<IVehiculoService>();
        _cacheMock = new Mock<ICache>();
        _controller = new VehiculosController(
            _serviceMock.Object,
            new Mock<IStorageService>().Object,
            _cacheMock.Object);
    }

    [Test]
    public async Task GetById_ConVehiculoEnCache_NoLlamaAlServicio()
    {
        var vehiculo = new VehiculoResponseDto { Id = VehiculoId };
        _cacheMock
            .Setup(x => x.GetTAsync<VehiculoResponseDto>(VehiculoCacheKeys.PorId(VehiculoId)))
            .ReturnsAsync(vehiculo);

        var response = await _controller.GetById(VehiculoId);

        Assert.That(((OkObjectResult)response).Value, Is.SameAs(vehiculo));
        _serviceMock.Verify(
            x => x.GetByIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetById_SinVehiculoEnCache_LoPideAlServicioYLoGuarda()
    {
        var vehiculo = new VehiculoResponseDto { Id = VehiculoId };
        _serviceMock
            .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<VehiculoResponseDto, DomainError>(vehiculo));

        var response = await _controller.GetById(VehiculoId);

        Assert.That(((OkObjectResult)response).Value, Is.SameAs(vehiculo));
        _cacheMock.Verify(
            x => x.SetAsync(
                VehiculoCacheKeys.PorId(VehiculoId), vehiculo, VehiculoCacheKeys.Duracion),
            Times.Once);
    }

    [Test]
    public async Task GetById_CuandoNoExiste_DevuelveNotFoundSinGuardar()
    {
        _serviceMock
            .Setup(x => x.GetByIdAsync(VehiculoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<VehiculoResponseDto, DomainError>(
                new DomainError("No existe", HttpStatusCode.NotFound)));

        var response = await _controller.GetById(VehiculoId);

        Assert.That(((ObjectResult)response).StatusCode, Is.EqualTo(404));
        _cacheMock.Verify(
            x => x.SetAsync(
                It.IsAny<string>(), It.IsAny<VehiculoResponseDto>(), It.IsAny<TimeSpan?>()),
            Times.Never);
    }

    [Test]
    public async Task GetAll_ConPaginaEnCache_NoLlamaAlServicio()
    {
        var pagina = new VehiculosPaginaDto([], 0, 0, false, false);
        ConfigurarVersion("v1");
        _cacheMock
            .Setup(x => x.GetTAsync<VehiculosPaginaDto>(VehiculoCacheKeys.Pagina("v1", 1, 10)))
            .ReturnsAsync(pagina);

        var response = await _controller.GetAll();

        Assert.That(((OkObjectResult)response).Value, Is.SameAs(pagina));
        _serviceMock.Verify(
            x => x.GetPaginatedVehiculosAsync(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetAll_SinPaginaEnCache_LaPideAlServicioYLaGuarda()
    {
        ConfigurarVersion("v1");
        ConfigurarPaginaDelServicio();

        var response = await _controller.GetAll(currentPage: 2, pageSize: 1);

        var pagina = (VehiculosPaginaDto)((OkObjectResult)response).Value!;
        Assert.Multiple(() =>
        {
            Assert.That(pagina.Items[0].Id, Is.EqualTo(VehiculoId));
            Assert.That(pagina.Count, Is.EqualTo(3));
            Assert.That(pagina.TotalPages, Is.EqualTo(3));
            Assert.That(pagina.HasPreviousPage, Is.True);
            Assert.That(pagina.HasNextPage, Is.True);
        });
        _cacheMock.Verify(
            x => x.SetAsync(
                VehiculoCacheKeys.Pagina("v1", 2, 1), pagina, VehiculoCacheKeys.Duracion),
            Times.Once);
    }

    [Test]
    public async Task GetAll_SinVersion_CreaUnaNueva()
    {
        ConfigurarPaginaDelServicio();

        var response = await _controller.GetAll(currentPage: 2, pageSize: 1);

        Assert.That(response, Is.InstanceOf<OkObjectResult>());
        _cacheMock.Verify(
            x => x.SetAsync(VehiculoCacheKeys.Version, It.IsAny<string>(), null),
            Times.Once);
    }

    [Test]
    public async Task GetAll_CuandoElServicioFalla_DevuelveElErrorSinGuardar()
    {
        ConfigurarVersion("v1");
        _serviceMock
            .Setup(x => x.GetPaginatedVehiculosAsync(0, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<
                (List<VehiculoResponseDto> items, int count, int totalPages,
                bool HasPreviousPage, bool HasNextPage), DomainError>(
                new DomainError("Página no válida", HttpStatusCode.BadRequest)));

        var response = await _controller.GetAll(currentPage: 0);

        Assert.That(((ObjectResult)response).StatusCode, Is.EqualTo(400));
        _cacheMock.Verify(
            x => x.SetAsync(
                It.IsAny<string>(), It.IsAny<VehiculosPaginaDto>(), It.IsAny<TimeSpan?>()),
            Times.Never);
    }

    private void ConfigurarVersion(string version) =>
        _cacheMock
            .Setup(x => x.GetTAsync<string>(VehiculoCacheKeys.Version))
            .ReturnsAsync(version);

    private void ConfigurarPaginaDelServicio()
    {
        List<VehiculoResponseDto> items = [new VehiculoResponseDto { Id = VehiculoId }];
        _serviceMock
            .Setup(x => x.GetPaginatedVehiculosAsync(2, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<
                (List<VehiculoResponseDto> items, int count, int totalPages,
                bool HasPreviousPage, bool HasNextPage), DomainError>(
                (items, 3, 3, true, true)));
    }
}
