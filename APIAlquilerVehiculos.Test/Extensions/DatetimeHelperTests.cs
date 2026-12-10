using System;
using NUnit.Framework;

[TestFixture]
public class DateTimeHelperTests
{
    [Test]
    public void ConvertirAUtc_FechaUtc_DebeDevolverLaMismaFecha()
    {
        // Arrange
        var fecha = new DateTime(
            2026, 12, 7, 10, 30, 0,
            DateTimeKind.Utc);

        // Act
        var resultado = DateTimeHelper.ConvertirAUtc(fecha);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado, Is.EqualTo(fecha));
            Assert.That(resultado.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public void ConvertirAUtc_FechaLocal_DebeConvertirAUtc()
    {
        // Arrange
        var fecha = new DateTime(
            2026, 12, 7, 10, 30, 0,
            DateTimeKind.Local);

        // Act
        var resultado = DateTimeHelper.ConvertirAUtc(fecha);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(
                resultado,
                Is.EqualTo(fecha.ToUniversalTime()));

            Assert.That(
                resultado.Kind,
                Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public void ConvertirAUtc_FechaUnspecified_DebeInterpretarlaComoHoraMadrid()
    {
        // Arrange
        var fecha = new DateTime(
            2026, 12, 7, 10, 30, 0,
            DateTimeKind.Unspecified);

        var zonaMadrid = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows()
                ? "Romance Standard Time"
                : "Europe/Madrid");

        var esperado = TimeZoneInfo.ConvertTimeToUtc(
            fecha,
            zonaMadrid);

        // Act
        var resultado = DateTimeHelper.ConvertirAUtc(fecha);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado, Is.EqualTo(esperado));
            Assert.That(resultado.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public void ConvertirAUtc_FechaUnspecified_Verano_DebeAplicarHorarioDeVerano()
    {
        // Arrange
        var fecha = new DateTime(
            2026, 7, 7, 10, 30, 0,
            DateTimeKind.Unspecified);

        // Act
        var resultado = DateTimeHelper.ConvertirAUtc(fecha);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Hour, Is.EqualTo(8));
            Assert.That(resultado.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }

    [Test]
    public void ConvertirAUtc_FechaUnspecified_Invierno_DebeAplicarHorarioDeInvierno()
    {
        // Arrange
        var fecha = new DateTime(
            2026, 12, 7, 10, 30, 0,
            DateTimeKind.Unspecified);

        // Act
        var resultado = DateTimeHelper.ConvertirAUtc(fecha);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(resultado.Hour, Is.EqualTo(9));
            Assert.That(resultado.Kind, Is.EqualTo(DateTimeKind.Utc));
        });
    }
}