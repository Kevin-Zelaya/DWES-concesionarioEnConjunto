using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Configuration;
using APIAlquilerVehiculos.Dtos.Email;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Services.Email;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Email;

/// <summary>
/// Tests de <see cref="EmailTemplates"/> y de las extensiones de <see cref="TemplatesGeneratorForReserva"/>.
/// Son funciones puras: reciben un DTO y devuelven HTML, así que basta con comprobar el texto generado.
/// </summary>
[TestFixture]
public class EmailTemplatesTests
{
    private EmailTemplates _templates = null!;

    [SetUp]
    public void SetUp() => _templates = new EmailTemplates();

    [Test]
    public void CreateBase_EncodesTitleAndKeepsContent()
    {
        // Act
        var html = _templates.CreateBase("<Título>", "<p>contenido</p>");

        // Assert: el título se codifica (evita inyección de HTML) y el contenido se inserta tal cual
        Assert.That(html, Does.Contain("&lt;T&#237;tulo&gt;").Or.Contain("&lt;Título&gt;"));
        Assert.That(html, Does.Contain("<p>contenido</p>"));
    }

    // Cada TipoAviso pinta la caja destacada con un color distinto
    [TestCase(TipoAvisoEmail.Exito, "#28a745")]
    [TestCase(TipoAvisoEmail.Advertencia, "#ffc107")]
    [TestCase(TipoAvisoEmail.Peligro, "#dc3545")]
    [TestCase(TipoAvisoEmail.Info, "#667eea")]
    public void GenerarHtml_Generico_PaintsTableAndColoredBox(TipoAvisoEmail tipo, string color)
    {
        // Arrange
        var dto = new NotificacionEmailDto(
            "a@b.com", "Ana", "Asunto", "Cabecera",
            new Dictionary<string, string> { ["Matrícula"] = "1234ABC" },
            "Mensaje importante", tipo);

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Cabecera"));
            Assert.That(html, Does.Contain("<table"));
            Assert.That(html, Does.Contain("1234ABC"));
            Assert.That(html, Does.Contain($"border-left: 4px solid {color}"));
        });
    }

    [Test]
    public void GenerarHtml_GenericoSinCamposNiMensaje_DoesNotPaintTableNorBox()
    {
        // Arrange: sin campos y con mensaje en blanco → no se pinta la tabla ni la caja
        var dto = new NotificacionEmailDto("a@b.com", "Ana", "Asunto", "Cabecera", [], "   ");

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.That(html, Does.Not.Contain("<table"));
        Assert.That(html, Does.Not.Contain("border-left: 4px solid"));
    }

    [Test]
    public void GenerarHtml_ParteTaller_UsesWarningBoxAndFields()
    {
        // Arrange
        var dto = new ParteTallerEmailDto("a@b.com", "Ana", "RES001", "Seat Ibiza", "Pinchazo", "Cambio de vehículo", "Le asignamos otro");

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("RES001"));
            Assert.That(html, Does.Contain("Pinchazo"));
            Assert.That(html, Does.Contain("#ffc107"));
            Assert.That(dto.Asunto, Does.Contain("RES001"));
        });
    }

    [Test]
    public void GenerarHtml_RecuperaContrasena_IncludesNewPassword()
    {
        // Arrange: contraseña de prueba inventada
        var dto = new RecuperaContrasenaEmailDto("a@b.com", "Ana", "Prueba-123");

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.That(html, Does.Contain("Prueba-123"));
        // El título pasa por WebUtility.HtmlEncode: la "ñ" se escribe como entidad HTML
        Assert.That(html, Does.Contain(System.Net.WebUtility.HtmlEncode("Contraseña restablecida")));
    }

    [Test]
    public void GenerarHtml_NuevoCliente_GreetsByName()
    {
        // Act
        var html = _templates.GenerarHtml(new NuevoClienteDto("a@b.com", "Ana"));

        // Assert
        Assert.That(html, Does.Contain(System.Net.WebUtility.HtmlEncode("¡Hola Ana!")));
        Assert.That(html, Does.Contain("Bienvenido"));
    }

    [Test]
    public void GenerarHtml_ReservaConfirmada_IncludesReservaData()
    {
        // Arrange
        var dto = new ReservaNotificationDto("a@b.com", "Ana", "RES001", "Seat Ibiza",
            new DateTime(2027, 1, 10, 10, 0, 0), new DateTime(2027, 1, 12, 10, 0, 0), 99.5m);

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(html, Does.Contain("Reserva confirmada"));
            Assert.That(html, Does.Contain("RES001"));
            Assert.That(html, Does.Contain("10/01/2027 10:00"));
        });
    }

    [Test]
    public void GenerarHtml_ReservaEstado_IncludesMessages()
    {
        // Arrange
        var dto = new ReservaEstadoNotificationDto("a@b.com", "Ana", "RES001", "Cancelada",
            "Su reserva ha sido cancelada", "Detalle", TipoAvisoEmail.Peligro);

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.That(html, Does.Contain("Su reserva ha sido cancelada"));
        Assert.That(html, Does.Contain(System.Net.WebUtility.HtmlEncode("Actualización de tu reserva RES001")));
    }

    [Test]
    public void GenerarHtml_ReservaUpdated_WithDetails_ListsEachProperty()
    {
        // Arrange: los detalles son un objeto anónimo; la plantilla recorre sus propiedades por reflexión
        var dto = new ReservaUpdatedNotificationDto("a@b.com", "Ana", "RES001", "Cambio",
            "Se han cambiado las fechas", "Detalle", TipoAvisoEmail.Info,
            new { Recogida = "10/01", Devolucion = "12/01" });

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.That(html, Does.Contain("<strong>Recogida:</strong> 10/01"));
        Assert.That(html, Does.Contain("<strong>Devolucion:</strong> 12/01"));
    }

    [Test]
    public void GenerarHtml_ReservaUpdated_WithoutDetails_ShowsNoDetailsMessage()
    {
        // Arrange
        var dto = new ReservaUpdatedNotificationDto("a@b.com", "Ana", "RES001", "Cambio",
            "Estado", "Mensaje", TipoAvisoEmail.Info, null);

        // Act
        var html = _templates.GenerarHtml(dto);

        // Assert
        Assert.That(html, Does.Contain("No hay detalles adicionales."));
    }

    [Test]
    public void GenerarHtml_WhenDtoTypeHasNoTemplate_ThrowsNotSupported()
    {
        // Arrange: un DTO "nuevo" sin plantilla (rama "_" del switch)
        var dto = new Mock<IEmailNotificacionDto>().Object;

        // Act + Assert
        Assert.Throws<NotSupportedException>(() => _templates.GenerarHtml(dto));
    }
}

/// <summary>
/// Tests de <see cref="NotificationEmailService"/> (genera el HTML y lo encola) y de la cola en memoria <see cref="EmailQueue"/>.
/// </summary>
[TestFixture]
public class NotificationEmailServiceTests
{
    [Test]
    public async Task EnviarAsync_EnqueuesGeneratedHtml()
    {
        // Arrange
        var queueMock = new Mock<IEmailQueue>();
        var service = new NotificationEmailService(
            queueMock.Object, NullLogger<NotificationEmailService>.Instance, new EmailTemplates());

        var pdf = new byte[] { 1, 2, 3 };

        // Act
        await service.EnviarAsync(new NuevoClienteDto("ana@test.local", "Ana"), default, pdf, "f.pdf");

        // Assert: se encola con el asunto del DTO y el adjunto
        queueMock.Verify(q => q.EnqueueAsync(
                "ana@test.local",
                "Bienvenido a Alquiler de Vehículos",
                It.Is<string>(html => html.Contains("Ana")),
                It.IsAny<CancellationToken>(),
                pdf,
                "f.pdf"),
            Times.Once);
    }

    [Test]
    public void EnviarAsync_WhenTemplateFails_DoesNotThrow()
    {
        // Arrange: un DTO sin plantilla hace que GenerarHtml lance excepción
        var queueMock = new Mock<IEmailQueue>();
        var service = new NotificationEmailService(
            queueMock.Object, NullLogger<NotificationEmailService>.Instance, new EmailTemplates());

        var dto = new Mock<IEmailNotificacionDto>();
        dto.SetupGet(d => d.EmailDestino).Returns("x@test.local");

        // Act + Assert: el error se registra en el log pero NUNCA rompe la operación de negocio (RF-35)
        Assert.DoesNotThrowAsync(async () => await service.EnviarAsync(dto.Object));
        queueMock.Verify(q => q.EnqueueAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>(), It.IsAny<byte[]?>(), It.IsAny<string?>()),
            Times.Never);
    }

    [Test]
    public async Task EmailQueue_EnqueueAndRetry_AreReadInOrder()
    {
        // Arrange
        var queue = new EmailQueue();
        var reintento = new EmailQueueMessage("b@test.local", "Reintento", "<p/>", [], "x.pdf", 2);

        // Act
        await queue.EnqueueAsync("a@test.local", "Primero", "<p>1</p>");
        await queue.EnqueueRetryAsync(reintento);

        // Leemos dos mensajes y cancelamos para que ReadAllAsync no se quede esperando
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var leidos = new List<EmailQueueMessage>();
        await foreach (var m in queue.DequeueAllAsync(cts.Token))
        {
            leidos.Add(m);
            if (leidos.Count == 2) break;
        }

        // Assert: un mensaje nuevo empieza con 0 intentos; el reintento conserva los suyos
        Assert.Multiple(() =>
        {
            Assert.That(leidos[0].Subject, Is.EqualTo("Primero"));
            Assert.That(leidos[0].Intentos, Is.EqualTo(0));
            Assert.That(leidos[1], Is.EqualTo(reintento));
        });
    }
}

/// <summary>
/// Tests de <see cref="EmailService"/> que no necesitan un servidor SMTP real:
/// validación de la dirección y fallo de conexión (se apunta a un puerto local cerrado).
/// </summary>
[TestFixture]
public class EmailServiceTests
{
    /// <summary>Crea el servicio apuntando a 127.0.0.1 en un puerto sin servidor SMTP.</summary>
    private static EmailService CrearServicio(bool ssl, int port) => new(
        Options.Create(new EmailSettings
        {
            Server = "127.0.0.1",
            Port = port,
            SenderName = "Test",
            SenderEmail = "noreply@test.local",
            EnableSsl = ssl
        }),
        NullLogger<EmailService>.Instance);

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("esto no es un email")]
    public async Task SendEmailAsync_WhenAddressIsInvalid_ReturnsFailure(string to)
    {
        // Act
        var result = await CrearServicio(false, 1).SendEmailAsync(to, "Asunto", "<p/>");

        // Assert: falla antes de intentar conectar
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("no es válida"));
    }

    // Se prueban las tres opciones de seguridad (sin SSL, SSL directo en 465 y StartTls en otro puerto).
    // En todos los casos la conexión falla porque no hay servidor → rama "catch (Exception)".
    [TestCase(false, 1)]
    [TestCase(true, 465)]
    [TestCase(true, 2)]
    public async Task SendEmailAsync_WhenSmtpServerIsUnreachable_ReturnsFailure(bool ssl, int port)
    {
        // Act: con PDF adjunto para recorrer también la rama del adjunto
        var result = await CrearServicio(ssl, port)
            .SendEmailAsync("ana@test.local", "Asunto", "<p/>", [1, 2, 3], "f.pdf");

        // Assert
        Assert.That(result.IsFailure, Is.True);
    }
}

/// <summary>
/// Tests de <see cref="EmailBackgroundWorker"/>: lee la cola y envía cada correo con reintentos.
/// Se usa la cola real (<see cref="EmailQueue"/>) y un <see cref="IEmailService"/> simulado.
/// </summary>
[TestFixture]
public class EmailBackgroundWorkerTests
{
    private EmailQueue _queue = null!;
    private Mock<IEmailService> _emailServiceMock = null!;
    private EmailBackgroundWorker _worker = null!;

    [SetUp]
    public void SetUp()
    {
        _queue = new EmailQueue();
        _emailServiceMock = new Mock<IEmailService>();

        // El worker crea un "scope" y pide IEmailService al contenedor de DI
        var services = new ServiceCollection();
        services.AddScoped(_ => _emailServiceMock.Object);
        var provider = services.BuildServiceProvider();

        _worker = new EmailBackgroundWorker(
            _queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<EmailBackgroundWorker>.Instance);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _worker.StopAsync(CancellationToken.None);
        _worker.Dispose();
    }

    [Test]
    public async Task Worker_WhenSendSucceeds_SendsEmailOnce()
    {
        // Arrange
        var enviado = new TaskCompletionSource();
        _emailServiceMock
            .Setup(s => s.SendEmailAsync("a@test.local", "Asunto", "<p/>", It.IsAny<byte[]?>(), It.IsAny<string>()))
            .ReturnsAsync(Result.Success<bool, DomainError>(true))
            .Callback(() => enviado.TrySetResult());

        await _worker.StartAsync(CancellationToken.None);

        // Act
        await _queue.EnqueueAsync("a@test.local", "Asunto", "<p/>");
        await enviado.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        _emailServiceMock.Verify(s => s.SendEmailAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]?>(), It.IsAny<string>()),
            Times.Once);
    }

    [Test]
    public async Task Worker_WhenSendFailsOnce_RetriesAndSucceeds()
    {
        // Arrange: el primer envío falla y el segundo funciona.
        // OJO: el worker espera 5 s antes del primer reintento, por eso este test tarda ~5 s.
        var intentos = 0;
        var segundoEnvio = new TaskCompletionSource();

        _emailServiceMock
            .Setup(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]?>(), It.IsAny<string>()))
            .ReturnsAsync(() => ++intentos == 1
                ? Result.Failure<bool, DomainError>(new DomainError("SMTP caído", System.Net.HttpStatusCode.InternalServerError))
                : Result.Success<bool, DomainError>(true))
            .Callback(() => { if (intentos == 2) segundoEnvio.TrySetResult(); });

        await _worker.StartAsync(CancellationToken.None);

        // Act
        await _queue.EnqueueAsync("a@test.local", "Asunto", "<p/>");
        await segundoEnvio.Task.WaitAsync(TimeSpan.FromSeconds(20));

        // Assert
        Assert.That(intentos, Is.EqualTo(2));
    }

    [Test]
    public async Task Worker_WhenMaxRetriesReached_DiscardsMessage()
    {
        // Arrange: el mensaje ya lleva 3 intentos; si vuelve a fallar se descarta (sin esperar ni reencolar)
        var llamadas = 0;
        var procesado = new TaskCompletionSource();

        _emailServiceMock
            .Setup(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]?>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Error inesperado"))
            .Callback(() => { llamadas++; procesado.TrySetResult(); });

        await _worker.StartAsync(CancellationToken.None);

        // Act
        await _queue.EnqueueRetryAsync(new EmailQueueMessage("a@test.local", "Asunto", "<p/>", [], "f.pdf", 3));
        await procesado.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Task.Delay(300); // margen para que el worker termine de gestionar el error

        // Assert: solo se intentó una vez (no se reencoló)
        Assert.That(llamadas, Is.EqualTo(1));
    }

    [Test]
    public async Task Worker_WhenCancelledWhileSending_StopsGracefully()
    {
        // Arrange: durante el envío se detiene el worker y el servicio lanza OperationCanceledException
        var detenido = new TaskCompletionSource();

        _emailServiceMock
            .Setup(s => s.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<byte[]?>(), It.IsAny<string>()))
            .Returns(() =>
            {
                // StopAsync cancela el token del worker de forma síncrona
                _ = _worker.StopAsync(CancellationToken.None);
                detenido.TrySetResult();
                throw new OperationCanceledException();
            });

        await _worker.StartAsync(CancellationToken.None);

        // Act
        await _queue.EnqueueAsync("a@test.local", "Asunto", "<p/>");
        await detenido.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert: el bucle termina sin propagar la excepción
        await _worker.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(_worker.ExecuteTask.IsCompletedSuccessfully, Is.True);
    }
}
