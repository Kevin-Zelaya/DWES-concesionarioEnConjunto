using System;
using NUnit.Framework;

[TestFixture]
public class IncidenciaServiceTests
{
    private IncidenciaService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new IncidenciaService();
    }


    [Test]
    public void Add_WhenIncidenciaIsNew_StoresIncidencia()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();

        // Act
        _service.Add(incidencia);

        // Assert
        var result = _service.Get(incidencia.ReservaId, incidencia.Tipo);

        Assert.That(result, Is.SameAs(incidencia));
    }

    [Test]
    public void Add_WhenIncidenciaAlreadyExists_DoesNotAddDuplicate()
    {
        // Arrange
        var primera = CrearIncidenciaValida();
        var segunda = CrearIncidenciaValida(
            descripcion: "Descripción diferente");

        // Act
        _service.Add(primera);
        _service.Add(segunda);

        // Assert
        var result = _service.Get(primera.ReservaId, primera.Tipo);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.SameAs(primera));
            Assert.That(_service.GetAll(), Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void Add_WhenSameReservationHasDifferentTypes_StoresBothIncidencias()
    {
        // Arrange
        var primera = CrearIncidenciaValida(
            tipo: TipoIncidencia.DevolucionTardia);

        var segunda = CrearIncidenciaValida(
            tipo: TipoIncidencia.VehiculoNoDisponible);

        // Act
        _service.Add(primera);
        _service.Add(segunda);

        // Assert
        Assert.That(_service.GetAll(), Has.Count.EqualTo(2));
    }


    [Test]
    public void Get_WhenIncidenciaExists_ReturnsIncidencia()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();
        _service.Add(incidencia);

        // Act
        var result = _service.Get(
            incidencia.ReservaId,
            incidencia.Tipo);

        // Assert
        Assert.That(result, Is.SameAs(incidencia));
    }

    [Test]
    public void Get_WhenIncidenciaDoesNotExist_ReturnsNull()
    {
        // Arrange

        // Act
        var result = _service.Get(
            999,
            TipoIncidencia.DevolucionTardia);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void GetAll_WhenIncidenciasExist_ReturnsAllIncidencias()
    {
        // Arrange
        var primera = CrearIncidenciaValida();

        var segunda = CrearIncidenciaValida(
            reservaId: 2,
            tipo: TipoIncidencia.VehiculoNoDisponible);

        _service.Add(primera);
        _service.Add(segunda);

        // Act
        var result = _service.GetAll();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result.Values, Does.Contain(primera));
            Assert.That(result.Values, Does.Contain(segunda));
        });
    }

    [Test]
    public void GetAll_WhenNoIncidenciasExist_ReturnsEmptyDictionary()
    {
        // Arrange

        // Act
        var result = _service.GetAll();

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public void GetAll_ReturnsIndependentCopyOfDictionary()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();
        _service.Add(incidencia);

        // Act
        var result = _service.GetAll();
        result.Clear();

        // Assert
        Assert.That(_service.GetAll(), Has.Count.EqualTo(1));
    }


    [Test]
    public void Update_WhenIncidenciaExists_UpdatesIncidencia()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();
        _service.Add(incidencia);

        var actualizada = CrearIncidenciaValida(
            descripcion: "Incidencia actualizada");

        var clave = $"{incidencia.ReservaId}_{incidencia.Tipo}";

        // Act
        _service.Update(clave, actualizada);

        // Assert
        var result = _service.Get(
            incidencia.ReservaId,
            incidencia.Tipo);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.SameAs(actualizada));
            Assert.That(result!.Descripcion, Is.EqualTo("Incidencia actualizada"));
        });
    }

    [Test]
    public void Update_WhenIncidenciaDoesNotExist_DoesNothing()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();

        // Act
        _service.Update("clave-inexistente", incidencia);

        // Assert
        Assert.That(_service.GetAll(), Is.Empty);
    }


    [Test]
    public void Delete_WhenIncidenciaExists_RemovesIncidencia()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();
        _service.Add(incidencia);

        // Act
        _service.Delete(
            incidencia.ReservaId,
            incidencia.Tipo);

        // Assert
        Assert.That(
            _service.Get(incidencia.ReservaId, incidencia.Tipo),
            Is.Null);
    }

    [Test]
    public void Delete_WhenIncidenciaDoesNotExist_DoesNothing()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();
        _service.Add(incidencia);

        // Act
        _service.Delete(999, TipoIncidencia.DevolucionTardia);

        // Assert
        Assert.That(_service.GetAll(), Has.Count.EqualTo(1));
    }


    [Test]
    public void DeleteAll_WhenReservationHasIncidencias_RemovesAllItsIncidencias()
    {
        // Arrange
        var primera = CrearIncidenciaValida(
            tipo: TipoIncidencia.DevolucionTardia);

        var segunda = CrearIncidenciaValida(
            tipo: TipoIncidencia.VehiculoNoDisponible);

        var tercera = CrearIncidenciaValida(reservaId: 2);

        _service.Add(primera);
        _service.Add(segunda);
        _service.Add(tercera);

        // Act
        _service.DeleteAll(1);

        // Assert
        var result = _service.GetAll();

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result.Values, Does.Contain(tercera));
        });
    }

    [Test]
    public void DeleteAll_WhenReservationDoesNotExist_DoesNothing()
    {
        // Arrange
        var incidencia = CrearIncidenciaValida();
        _service.Add(incidencia);

        // Act
        _service.DeleteAll(999);

        // Assert
        Assert.That(_service.GetAll(), Has.Count.EqualTo(1));
    }


    private static IncidenciaReserva CrearIncidenciaValida(
        long reservaId = 1,
        TipoIncidencia tipo = TipoIncidencia.DevolucionTardia,
        string descripcion = "Incidencia de prueba")
    {
        return new IncidenciaReserva(
            ReservaId: reservaId,
            CodigoReferencia: "ABC123",
            ClienteId: 10,
            Nombre: "Cliente de prueba",
            Email: "cliente@test.com",
            VehiculoId: "VEH-001",
            Tipo: tipo,
            Descripcion: descripcion,
            FechaDeteccion: DateTime.UtcNow,
            FechaUltimaNotificacion: null
        );
    }

}