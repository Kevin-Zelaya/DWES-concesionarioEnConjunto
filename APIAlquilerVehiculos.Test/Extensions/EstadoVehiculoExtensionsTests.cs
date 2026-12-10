using NUnit.Framework;
using APIAlquilerVehiculos.Models.Enums;

[TestFixture]
public class EstadoVehiculoExtensionsTests
{
    [TestCase(EstadoEnum.Disponible, EstadoEnum.Reservado, true)]
    [TestCase(EstadoEnum.Disponible, EstadoEnum.Retirado, true)]
    [TestCase(EstadoEnum.Disponible, EstadoEnum.EnAlquiler, false)]
    [TestCase(EstadoEnum.Disponible, EstadoEnum.EnMantenimiento, false)]

    [TestCase(EstadoEnum.Reservado, EstadoEnum.Disponible, true)]
    [TestCase(EstadoEnum.Reservado, EstadoEnum.EnAlquiler, true)]
    [TestCase(EstadoEnum.Reservado, EstadoEnum.Retirado, false)]
    [TestCase(EstadoEnum.Reservado, EstadoEnum.EnMantenimiento, false)]

    [TestCase(EstadoEnum.EnAlquiler, EstadoEnum.Disponible, true)]
    [TestCase(EstadoEnum.EnAlquiler, EstadoEnum.Reservado, true)]
    [TestCase(EstadoEnum.EnAlquiler, EstadoEnum.EnMantenimiento, true)]
    [TestCase(EstadoEnum.EnAlquiler, EstadoEnum.Retirado, false)]

    [TestCase(EstadoEnum.Retirado, EstadoEnum.EnMantenimiento, true)]
    [TestCase(EstadoEnum.Retirado, EstadoEnum.Disponible, false)]
    [TestCase(EstadoEnum.Retirado, EstadoEnum.Reservado, false)]

    [TestCase(EstadoEnum.EnMantenimiento, EstadoEnum.Disponible, true)]
    [TestCase(EstadoEnum.EnMantenimiento, EstadoEnum.Reservado, false)]
    [TestCase(EstadoEnum.EnMantenimiento, EstadoEnum.EnAlquiler, false)]
    [TestCase(EstadoEnum.EnMantenimiento, EstadoEnum.Retirado, false)]
    public void PuedeTransicionarA_DebeDevolverResultadoEsperado(
        EstadoEnum estadoActual,
        EstadoEnum nuevoEstado,
        bool esperado)
    {
        // Act
        var resultado = estadoActual.PuedeTransicionarA(nuevoEstado);

        // Assert
        Assert.That(resultado, Is.EqualTo(esperado));
    }
}