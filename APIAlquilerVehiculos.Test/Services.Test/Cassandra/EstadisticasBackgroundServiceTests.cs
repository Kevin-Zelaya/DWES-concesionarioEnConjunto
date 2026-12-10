
using System;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Services.Cassandra;
using APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Cassandra;

[TestFixture]
public class EstadisticasBackgroundServiceTests
{
    private Mock<IEstadisticasService> _estadisticasServiceMock = null!;

    private ServiceProvider _serviceProvider = null!;

    private EstadisticasBackgroundService _backgroundService = null!;

    [SetUp]
    public void SetUp()
    {
        // Mock del servicio de estadísticas.
        _estadisticasServiceMock = new Mock<IEstadisticasService>();

        // Creamos un contenedor de dependencias para las pruebas.
        var services = new ServiceCollection();

        services.AddSingleton(_estadisticasServiceMock.Object);

        _serviceProvider = services.BuildServiceProvider();

        // Creamos el BackgroundService con sus dependencias.
        _backgroundService = new EstadisticasBackgroundService(
            _serviceProvider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<EstadisticasBackgroundService>.Instance
        );
    }

    [TearDown]
    public async Task TearDown()
    {
        // Detenemos el BackgroundService.
        await _backgroundService.StopAsync(CancellationToken.None);

        // Liberamos sus recursos.
        _backgroundService.Dispose();

        await _serviceProvider.DisposeAsync();
    }

    [Test]
    public async Task ExecuteAsync_AlIniciarse_CalculaEstadisticasDelMesActual()
    {
        // Arrange
        var ejecucion = new TaskCompletionSource<DateOnly>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _estadisticasServiceMock
            .Setup(s => s.CalcularEstadisticasReservasMesAsync(
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .Callback<DateOnly, CancellationToken>((mes, ct) =>
            {
                ejecucion.TrySetResult(mes);
            })
            .Returns(Task.CompletedTask);

        var mesEsperado = new DateOnly(
            DateTime.Now.Year,
            DateTime.Now.Month,
            1);

        // Act
        await _backgroundService.StartAsync(CancellationToken.None);

        var mesCalculado = await ejecucion.Task.WaitAsync(
            TimeSpan.FromSeconds(5));

        // Assert
        Assert.That(mesCalculado, Is.EqualTo(mesEsperado));

        _estadisticasServiceMock.Verify(s =>
            s.CalcularEstadisticasReservasMesAsync(
                mesEsperado,
                It.IsAny<CancellationToken>()),
            Times.Once);

        await _backgroundService.StopAsync(CancellationToken.None);
    }
}
