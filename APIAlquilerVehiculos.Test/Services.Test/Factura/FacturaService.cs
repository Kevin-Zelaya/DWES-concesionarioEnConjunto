using System;
using APIAlquilerVehiculos.Models.Reservas;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using QuestPDF.Infrastructure;

[TestFixture]
public class FacturaServiceTests
{
    private Mock<ILogger<FacturaService>> _logger = null!;
    private FacturaService _service = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    [SetUp]
    public void SetUp()
    {
        _logger = new Mock<ILogger<FacturaService>>();

        _service = new FacturaService(_logger.Object);
    }

    [Test]
    public void GenerarFacturaPdf_ReservaNula_DebeLanzarArgumentNullException()
    {
        // Act + Assert
        Assert.Throws<ArgumentNullException>(() =>
            _service.GenerarFacturaPdf(null!));
    }

    [Test]
    public void GenerarFacturaPdf_ReservaValida_DebeGenerarPdf()
    {
        // Arrange
        var reserva = new Reserva
        {
            CodigoRefencia = "RES-001",
            Lineas = []
        };

        // Act
        var resultado = _service.GenerarFacturaPdf(reserva);

        // Assert
        Assert.That(resultado, Is.Not.Null);
        Assert.That(resultado, Is.Not.Empty);
    }

    [Test]
    public void GenerarFacturaPdf_ReservaValida_DebeRegistrarInformacion()
    {
        // Arrange
        var reserva = new Reserva
        {
            CodigoRefencia = "RES-001",
            Lineas = []
        };

        // Act
        _service.GenerarFacturaPdf(reserva);

        // Assert
        _logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) =>
                    v.ToString()!.Contains(
                        "Factura generada para la reserva")),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}