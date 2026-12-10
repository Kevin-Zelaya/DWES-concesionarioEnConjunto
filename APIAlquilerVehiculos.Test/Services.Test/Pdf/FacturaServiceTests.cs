using System;
using System.Text;
using APIAlquilerVehiculos.Models.Reservas;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace APIAlquilerVehiculos.Test.Services.Test.Pdf;

/// <summary>
/// Tests de <see cref="FacturaService"/> y, de paso, de <see cref="FacturaPdfDocument"/>:
/// se genera un PDF real en memoria con QuestPDF (no hace falta ningún servicio externo).
/// </summary>
[TestFixture]
public class FacturaServiceTests
{
    private Mock<ILogger<FacturaService>> _loggerMock = null!;
    private FacturaService _service = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        // QuestPDF exige declarar la licencia antes de generar documentos.
        // En la API se hace en Program.cs; en los tests no se ejecuta Program, así que lo hacemos aquí.
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
    }

    [SetUp]
    public void SetUp()
    {
        _loggerMock = new Mock<ILogger<FacturaService>>();
        _service = new FacturaService(_loggerMock.Object);
    }

    [Test]
    public void GenerarFacturaPdf_ConReservaNula_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _service.GenerarFacturaPdf(null!));
    }

    [Test]
    public void GenerarFacturaPdf_ConReservaValida_DevuelveUnPdfYLoRegistra()
    {
        // Arrange: reserva de 2 días con dos líneas (la tabla recorre el foreach)
        var reserva = new Reserva
        {
            Id = 5,
            CodigoRefencia = "RES005",
            FechaRecogida = new DateTime(2027, 1, 11, 12, 0, 0, DateTimeKind.Utc),
            FechaDevolucion = new DateTime(2027, 1, 13, 12, 0, 0, DateTimeKind.Utc),
            PrecioTotal = 130m,
            Lineas =
            [
                new LineaReserva { Concepto = "Alquiler vehículo", Cantidad = 2, PrecioUnitario = 50m, Subtotal = 100m },
                new LineaReserva { Concepto = "Silla bebé", Cantidad = 1, PrecioUnitario = 30m, Subtotal = 30m }
            ]
        };

        // Act
        var pdf = _service.GenerarFacturaPdf(reserva);

        // Assert: todo PDF empieza por la cabecera "%PDF"
        Assert.That(pdf, Is.Not.Empty);
        Assert.That(Encoding.ASCII.GetString(pdf, 0, 4), Is.EqualTo("%PDF"));
        VerificarLog(LogLevel.Information, Times.Once());
    }

    [Test]
    public void GenerarFacturaPdf_SiFallaLaGeneracion_RegistraErrorYRelanzaLaExcepcion()
    {
        // Arrange: Lineas a null provoca una NullReferenceException dentro de Compose (en el foreach)
        var reserva = new Reserva { Id = 6, CodigoRefencia = "RES006", Lineas = null! };

        // Act + Assert: el catch registra el error y hace "throw;" (relanza la misma excepción)
        Assert.That(() => _service.GenerarFacturaPdf(reserva), Throws.Exception);
        VerificarLog(LogLevel.Error, Times.Once());
    }

    // Comprueba cuántas veces se llamó al logger con un nivel concreto.
    // (LogInformation/LogError son métodos de extensión: por debajo llaman a ILogger.Log)
    private void VerificarLog(LogLevel nivel, Times veces) =>
        _loggerMock.Verify(x => x.Log(
                nivel,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            veces);
}
