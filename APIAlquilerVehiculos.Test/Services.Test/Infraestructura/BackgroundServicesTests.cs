using System;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Dtos.Email;
using APIAlquilerVehiculos.Services.Cassandra;
using APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using APIAlquilerVehiculos.Services.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Infraestructura;

/// <summary>
/// Tests de los servicios en segundo plano (BackgroundService) que se ejecutan cada minuto.
/// </summary>
/// <remarks>
/// Cómo se prueban:
/// 1. StartAsync arranca ExecuteAsync. En .NET 10 ExecuteAsync se lanza en otro hilo, así que el test
///    espera una "señal" (un TaskCompletionSource) que se activa cuando el servicio ha hecho su trabajo.
/// 2. StopAsync cancela el token: el Task.Delay(1 minuto) se interrumpe y el servicio termina.
/// Para el camino "OperationCanceledException + token cancelado", el propio mock llama a StopAsync y lanza la excepción.
/// </remarks>
[TestFixture]
public class BackgroundServicesTests
{
    /// <summary>Crea un IServiceScopeFactory cuyo contenedor solo tiene los servicios indicados.</summary>
    private static IServiceScopeFactory CrearScopeFactory(Action<IServiceCollection> registrar)
    {
        var services = new ServiceCollection();
        registrar(services);
        return services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
    }

    /// <summary>Arranca el servicio, espera a la señal (una vuelta completa del bucle) y lo para.</summary>
    private static async Task EjecutarUnaVueltaAsync(BackgroundService servicio, Task senal)
    {
        await servicio.StartAsync(CancellationToken.None);
        await senal.WaitAsync(TimeSpan.FromSeconds(10));
        await servicio.StopAsync(CancellationToken.None);
        servicio.Dispose();
    }

    /// <summary>
    /// Logger de prueba que avisa (completa <see cref="ErrorRegistrado"/>) cuando se registra un error.
    /// Sirve para saber cuándo el servicio ha pasado por su "catch (Exception)".
    /// </summary>
    private sealed class LoggerConSenal<T> : ILogger<T>
    {
        public TaskCompletionSource ErrorRegistrado { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Error) ErrorRegistrado.TrySetResult();
        }
    }

    // =========================
    // ReservaBackgroundService
    // =========================

    [Test]
    public async Task ReservaBackgroundService_RunsAllProcessesInOrder()
    {
        // Arrange: MockSequence obliga a que los 4 procesos se llamen en este orden
        var fin = new TaskCompletionSource();
        var reservaMock = new Mock<IReservaService>(MockBehavior.Strict);
        var secuencia = new MockSequence();
        reservaMock.InSequence(secuencia).Setup(r => r.ProcesarReservasPendientesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        reservaMock.InSequence(secuencia).Setup(r => r.ProcesarDevolucionesTardiasAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        reservaMock.InSequence(secuencia).Setup(r => r.ProcesarVehiculosNoDisponiblesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        reservaMock.InSequence(secuencia).Setup(r => r.ProcesarReservasPendientesDePagoAsync(It.IsAny<CancellationToken>()))
            .Returns(() => { fin.TrySetResult(); return Task.CompletedTask; });

        var servicio = new ReservaBackgroundService(
            CrearScopeFactory(s => s.AddScoped(_ => reservaMock.Object)),
            new LoggerConSenal<ReservaBackgroundService>());

        // Act
        await EjecutarUnaVueltaAsync(servicio, fin.Task);

        // Assert
        reservaMock.Verify(r => r.ProcesarReservasPendientesDePagoAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ReservaBackgroundService_WhenProcessThrows_LogsAndContinues()
    {
        // Arrange: el primer proceso falla; el servicio registra el error y no se cae
        var reservaMock = new Mock<IReservaService>();
        reservaMock
            .Setup(r => r.ProcesarReservasPendientesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("BD caída"));

        var logger = new LoggerConSenal<ReservaBackgroundService>();
        var servicio = new ReservaBackgroundService(
            CrearScopeFactory(s => s.AddScoped(_ => reservaMock.Object)), logger);

        // Act
        await EjecutarUnaVueltaAsync(servicio, logger.ErrorRegistrado.Task);

        // Assert: tras el error no se ejecutan los siguientes procesos de esa vuelta
        reservaMock.Verify(r => r.ProcesarDevolucionesTardiasAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ReservaBackgroundService_WhenCancelledDuringProcess_ExitsLoop()
    {
        // Arrange
        ReservaBackgroundService servicio = null!;
        var reservaMock = new Mock<IReservaService>();
        reservaMock
            .Setup(r => r.ProcesarReservasPendientesAsync(It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                _ = servicio.StopAsync(CancellationToken.None); // cancela el token del servicio
                throw new OperationCanceledException();
            });

        servicio = new ReservaBackgroundService(
            CrearScopeFactory(s => s.AddScoped(_ => reservaMock.Object)),
            new LoggerConSenal<ReservaBackgroundService>());

        // Act
        await servicio.StartAsync(CancellationToken.None);

        // Assert: el bucle termina con "break" (la tarea acaba sin error)
        await servicio.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.That(servicio.ExecuteTask.IsCompletedSuccessfully, Is.True);
    }

    // =========================
    // EstadisticasBackgroundService
    // =========================

    [Test]
    public async Task EstadisticasBackgroundService_CalculatesCurrentMonth()
    {
        // Arrange
        var fin = new TaskCompletionSource();
        var estadisticasMock = new Mock<IEstadisticasService>();
        estadisticasMock
            .Setup(e => e.CalcularEstadisticasReservasMesAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Returns(() => { fin.TrySetResult(); return Task.CompletedTask; });

        var servicio = new EstadisticasBackgroundService(
            CrearScopeFactory(s => s.AddScoped(_ => estadisticasMock.Object)),
            new LoggerConSenal<EstadisticasBackgroundService>());

        // Act
        await EjecutarUnaVueltaAsync(servicio, fin.Task);

        // Assert: siempre se pide el día 1 del mes actual
        var ahora = DateTime.Now;
        estadisticasMock.Verify(e => e.CalcularEstadisticasReservasMesAsync(
                new DateOnly(ahora.Year, ahora.Month, 1), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task EstadisticasBackgroundService_WhenCalculationThrows_LogsError()
    {
        // Arrange
        var estadisticasMock = new Mock<IEstadisticasService>();
        estadisticasMock
            .Setup(e => e.CalcularEstadisticasReservasMesAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Cassandra caída"));

        var logger = new LoggerConSenal<EstadisticasBackgroundService>();
        var servicio = new EstadisticasBackgroundService(
            CrearScopeFactory(s => s.AddScoped(_ => estadisticasMock.Object)), logger);

        // Act
        await EjecutarUnaVueltaAsync(servicio, logger.ErrorRegistrado.Task);

        // Assert: se llegó al log de error y el servicio se paró sin excepciones
        Assert.That(logger.ErrorRegistrado.Task.IsCompleted, Is.True);
    }

    [Test]
    public async Task EstadisticasBackgroundService_WhenCancelledDuringCalculation_ExitsLoop()
    {
        // Arrange
        EstadisticasBackgroundService servicio = null!;
        var estadisticasMock = new Mock<IEstadisticasService>();
        estadisticasMock
            .Setup(e => e.CalcularEstadisticasReservasMesAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                _ = servicio.StopAsync(CancellationToken.None);
                throw new OperationCanceledException();
            });

        servicio = new EstadisticasBackgroundService(
            CrearScopeFactory(s => s.AddScoped(_ => estadisticasMock.Object)),
            new LoggerConSenal<EstadisticasBackgroundService>());

        // Act
        await servicio.StartAsync(CancellationToken.None);

        // Assert
        await servicio.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.That(servicio.ExecuteTask.IsCompletedSuccessfully, Is.True);
    }

    // =========================
    // ReservaIncidenciaBackgroundService
    // =========================

    [Test]
    public async Task ReservaIncidenciaBackgroundService_NotifiesPendingIncidenciasAndSkipsRecentOnes()
    {
        // Arrange: tres incidencias
        var incidencias = new IncidenciaService();
        // 1) Devolución tardía nunca notificada → se notifica
        incidencias.Add(CrearIncidencia(1, TipoIncidencia.DevolucionTardia, null));
        // 2) Vehículo no disponible notificado hace 2 días → se vuelve a notificar
        incidencias.Add(CrearIncidencia(2, TipoIncidencia.VehiculoNoDisponible, DateTime.UtcNow.AddDays(-2)));
        // 3) Notificada hace 1 hora → se salta (aún no han pasado 24 h)
        incidencias.Add(CrearIncidencia(3, TipoIncidencia.DevolucionTardia, DateTime.UtcNow.AddHours(-1)));

        var notificationMock = new Mock<INotificationService>();

        // La señal se activa al enviar el segundo correo (las dos incidencias notificables)
        var correos = 0;
        var fin = new TaskCompletionSource();
        var emailMock = new Mock<INotificationEmailService>();
        emailMock
            .Setup(e => e.EnviarAsync(It.IsAny<IEmailNotificacionDto>(), It.IsAny<CancellationToken>(), null, null))
            .Returns(() => { if (Interlocked.Increment(ref correos) == 2) fin.TrySetResult(); return Task.CompletedTask; });

        var servicio = new ReservaIncidenciaBackgroundService(
            CrearScopeFactory(s =>
            {
                s.AddSingleton(incidencias);
                s.AddScoped(_ => notificationMock.Object);
                s.AddScoped(_ => emailMock.Object);
            }),
            new LoggerConSenal<ReservaIncidenciaBackgroundService>());

        // Act
        await EjecutarUnaVueltaAsync(servicio, fin.Task);

        // Assert: se notifican las incidencias 1 y 2 (SignalR + correo), no la 3
        notificationMock.Verify(n => n.NotifyUserAsync(It.IsAny<string>(), It.IsAny<ResourceNotification<string>>()), Times.Exactly(2));
        emailMock.Verify(e => e.EnviarAsync(
                It.Is<ReservaEstadoNotificationDto>(d => d.MensajeEstado.Contains("devolución")),
                It.IsAny<CancellationToken>(), null, null),
            Times.Once);
        emailMock.Verify(e => e.EnviarAsync(
                It.Is<ReservaEstadoNotificationDto>(d => d.MensajeEstado.Contains("otro usuario")),
                It.IsAny<CancellationToken>(), null, null),
            Times.Once);

        // Y se guarda la fecha de la última notificación
        Assert.That(incidencias.Get(1, TipoIncidencia.DevolucionTardia)!.FechaUltimaNotificacion, Is.Not.Null);
    }

    [Test]
    public async Task ReservaIncidenciaBackgroundService_WhenDependencyMissing_LogsError()
    {
        // Arrange: contenedor vacío → GetRequiredService lanza excepción dentro del try
        var logger = new LoggerConSenal<ReservaIncidenciaBackgroundService>();
        var servicio = new ReservaIncidenciaBackgroundService(CrearScopeFactory(_ => { }), logger);

        // Act
        await EjecutarUnaVueltaAsync(servicio, logger.ErrorRegistrado.Task);

        // Assert
        Assert.That(logger.ErrorRegistrado.Task.IsCompleted, Is.True);
    }

    [Test]
    public async Task ReservaIncidenciaBackgroundService_WhenCancelledWhileNotifying_ExitsLoop()
    {
        // Arrange
        ReservaIncidenciaBackgroundService servicio = null!;
        var incidencias = new IncidenciaService();
        incidencias.Add(CrearIncidencia(1, TipoIncidencia.DevolucionTardia, null));

        var notificationMock = new Mock<INotificationService>();
        notificationMock
            .Setup(n => n.NotifyUserAsync(It.IsAny<string>(), It.IsAny<ResourceNotification<string>>()))
            .Returns(() =>
            {
                _ = servicio.StopAsync(CancellationToken.None);
                throw new OperationCanceledException();
            });

        servicio = new ReservaIncidenciaBackgroundService(
            CrearScopeFactory(s =>
            {
                s.AddSingleton(incidencias);
                s.AddScoped(_ => notificationMock.Object);
                s.AddScoped(_ => new Mock<INotificationEmailService>().Object);
            }),
            new LoggerConSenal<ReservaIncidenciaBackgroundService>());

        // Act
        await servicio.StartAsync(CancellationToken.None);

        // Assert
        await servicio.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.That(servicio.ExecuteTask.IsCompletedSuccessfully, Is.True);
    }

    private static IncidenciaReserva CrearIncidencia(long reservaId, TipoIncidencia tipo, DateTime? ultimaNotificacion) =>
        new(reservaId, $"RES{reservaId:000}", 100 + reservaId, "Ana", "ana@test.local", "vehiculo01",
            tipo, "Descripción de prueba", DateTime.UtcNow, ultimaNotificacion);
}
