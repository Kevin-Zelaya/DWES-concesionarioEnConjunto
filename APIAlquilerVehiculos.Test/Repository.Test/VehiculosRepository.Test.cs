
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Entities.FluenApi;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Repository.Test;

[TestFixture]
public class VehiculosRepository_Test
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("Vehiculo_test")
        .WithUsername("VehiculoTest")
        .WithPassword("Test")
        .Build();

    private AppDbContext _context = null!;
    private VehiculoRepository _repository = null!;
    private Mock<INotificationService> _notificationMock = null!;
    private long _marcaId;

    [OneTimeSetUp]
    public async Task StartPostgresAsync()
    {
        await _postgres.StartAsync();
    }

    [SetUp]
    public async Task SetUpAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _context = new AppDbContext(options);

        await _context.Database.EnsureDeletedAsync();
        await _context.Database.EnsureCreatedAsync();

        var marca = new Marca
        {
            Nombre = "Volkswagen",
            Wb = "https://www.volkswagen.es",
            Pais = "Alemania",
            Activo = true
        };

        await _context.Marcas.AddAsync(marca);
        await _context.SaveChangesAsync();

        _marcaId = marca.Id;

        _notificationMock = new Mock<INotificationService>();
        _repository = new VehiculoRepository(_context, _notificationMock.Object);
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _context.DisposeAsync();
    }

    [OneTimeTearDown]
    public async Task StopPostgresAsync()
    {
        await _postgres.DisposeAsync();
    }

    // GET ALL

    [Test]
    public async Task GetAllAsync_DevuelveSoloVehiculosActivos()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"),
            CrearVehiculo("vehiculo002", "AAA0002", activo: false));

        var result = await _repository.GetAllAsync();

        Assert.That(result.Select(v => v.Id),
            Is.EqualTo(new[] { "vehiculo001" }));
    }

    // PAGINACIÓN

    [Test]
    public async Task GetPaginatedVehiculosAsync_DevuelvePrimeraPaginaYMetadatos()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"),
            CrearVehiculo("vehiculo002", "AAA0002"),
            CrearVehiculo("vehiculo003", "AAA0003"),
            CrearVehiculo("vehiculo004", "AAA0004", activo: false));

        var (items, count, totalPages, hasPreviousPage, hasNextPage) =
            await _repository.GetPaginatedVehiculosAsync(1, 2);

        Assert.Multiple(() =>
        {
            Assert.That(items.Select(v => v.Id),
                Is.EqualTo(new[] { "vehiculo001", "vehiculo002" }));

            Assert.That(count, Is.EqualTo(3));
            Assert.That(totalPages, Is.EqualTo(2));
            Assert.That(hasPreviousPage, Is.False);
            Assert.That(hasNextPage, Is.True);
        });
    }

    [Test]
    public async Task GetPaginatedVehiculosAsync_DevuelveUltimaPaginaYMetadatos()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"),
            CrearVehiculo("vehiculo002", "AAA0002"),
            CrearVehiculo("vehiculo003", "AAA0003"));

        var (items, count, totalPages, hasPreviousPage, hasNextPage) =
            await _repository.GetPaginatedVehiculosAsync(2, 2);

        Assert.Multiple(() =>
        {
            Assert.That(items.Select(v => v.Id),
                Is.EqualTo(new[] { "vehiculo003" }));

            Assert.That(count, Is.EqualTo(3));
            Assert.That(totalPages, Is.EqualTo(2));
            Assert.That(hasPreviousPage, Is.True);
            Assert.That(hasNextPage, Is.False);
        });
    }

    [Test]
    public async Task GetPaginatedVehiculosAsync_SinVehiculosActivos_DevuelvePaginaVacia()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001", activo: false));

        var (items, count, totalPages, hasPreviousPage, hasNextPage) =
            await _repository.GetPaginatedVehiculosAsync(1, 10);

        Assert.Multiple(() =>
        {
            Assert.That(items, Is.Empty);
            Assert.That(count, Is.Zero);
            Assert.That(totalPages, Is.Zero);
            Assert.That(hasPreviousPage, Is.False);
            Assert.That(hasNextPage, Is.False);
        });
    }

    [Test]
    public async Task GetPaginatedVehiculosAsync_ConTokenCancelado_LanzaOperationCanceledException()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await _repository.GetPaginatedVehiculosAsync(
                1, 10, cancellation.Token));
    }

    // GET BY ID

    [Test]
    public async Task GetByIdAsync_ConIdExistente_DevuelveVehiculo()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"));

        var result = await _repository.GetByIdAsync("vehiculo001");

        Assert.That(result?.Matricula, Is.EqualTo("AAA0001"));
    }

    [Test]
    public async Task GetByIdAsync_ConIdInexistente_DevuelveNull()
    {
        var result = await _repository.GetByIdAsync("no-existe");

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetByIdAsync_ConVehiculoInactivo_DevuelveNull()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001", activo: false));

        var result = await _repository.GetByIdAsync("vehiculo001");

        Assert.That(result, Is.Null);
    }

    // GET BY MATRÍCULA

    [Test]
    public async Task GetByMatriculaAsync_ConMatriculaExistente_DevuelveVehiculo()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"));

        var result = await _repository.GetByMatriculaAsync("AAA0001");

        Assert.Multiple(() =>
        {
            Assert.That(result?.Id, Is.EqualTo("vehiculo001"));
            Assert.That(result?.Marca?.Nombre, Is.EqualTo("Volkswagen"));
            Assert.That(result?.Album, Is.Not.Null);
        });
    }

    [Test]
    public async Task Consultas_ConMarcaDadaDeBaja_SiguenDevolviendoElVehiculo()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"));

        var marca = await _context.Marcas.SingleAsync();
        marca.Activo = false;
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        var todos = await _repository.GetAllAsync();
        var porId = await _repository.GetByIdAsync("vehiculo001");
        var porMatricula = await _repository.GetByMatriculaAsync("AAA0001");

        Assert.Multiple(() =>
        {
            Assert.That(todos, Has.Count.EqualTo(1));
            Assert.That(porId?.Marca?.Nombre, Is.EqualTo("Volkswagen"));
            Assert.That(porMatricula?.Marca?.Nombre, Is.EqualTo("Volkswagen"));
        });
    }

    [Test]
    public async Task GetByMatriculaAsync_ConMatriculaInexistente_DevuelveNull()
    {
        var result = await _repository.GetByMatriculaAsync("ZZZ9999");

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetByMatriculaAsync_ConVehiculoInactivo_DevuelveNull()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001", activo: false));

        var result = await _repository.GetByMatriculaAsync("AAA0001");

        Assert.That(result, Is.Null);
    }

    // GET BY CATEGORY

    [Test]
    public async Task GetByCategoriaAsync_DevuelveSoloVehiculosActivosDeLaCategoria()
    {
        var sedan = CrearVehiculo("vehiculo001", "AAA0001");
        var otroSedanInactivo = CrearVehiculo("vehiculo002", "AAA0002", activo: false);
        var suv = CrearVehiculo("vehiculo003", "AAA0003");
        suv.categoria = CategoriaEnum.Suv;
        await AddVehiculosAsync(sedan, otroSedanInactivo, suv);

        var result = await _repository.GetByCategoriaAsync(CategoriaEnum.Sedan);

        Assert.That(result.Select(v => v.Id), Is.EqualTo(new[] { "vehiculo001" }));
    }

    // CREATE

    [Test]
    public async Task CreateAsync_GuardaVehiculoConIdEstadoYFechas()
    {
        var vehiculo = CrearVehiculo(null!, "AAA0001", activo: false);

        var result = await _repository.CreateAsync(vehiculo);

        var stored = await _context.Vehiculos
            .AsNoTracking()
            .SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.Id, Is.Not.Empty);
            Assert.That(result.Id, Has.Length.EqualTo(11));
            Assert.That(result.Activo, Is.True);
            Assert.That(result.CreatedAt, Is.Not.Null);
            Assert.That(result.UpdatedAt, Is.Not.Null);

            Assert.That(stored.Id, Is.EqualTo(result.Id));
            Assert.That(stored.Activo, Is.True);
        });
    }

    // UPDATE

    [Test]
    public async Task UpdateAsync_ConVehiculoExistente_PersisteCambios()
    {
        var currentUtc = DateTime.UtcNow;
        var createdAt = new DateTime(
            currentUtc.Ticks - currentUtc.Ticks % 10,
            DateTimeKind.Utc);

        var existing = CrearVehiculo("vehiculo001", "AAA0001");
        existing.CreatedAt = createdAt;

        await AddVehiculosAsync(existing);

        var updated = CrearVehiculo("vehiculo001", "AAA0001");
        updated.Color = "Azul";

        var result = await _repository.UpdateAsync(updated);

        var stored = await _context.Vehiculos
            .AsNoTracking()
            .SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result?.Color, Is.EqualTo("Azul"));
            Assert.That(result?.UpdatedAt, Is.Not.Null);
            Assert.That(result?.CreatedAt, Is.EqualTo(createdAt));

            Assert.That(stored.Color, Is.EqualTo("Azul"));
        });
    }

    [Test]
    public async Task UpdateAsync_ConVehiculoInexistente_DevuelveNull()
    {
        var result = await _repository.UpdateAsync(
            CrearVehiculo("vehiculo001", "AAA0001"));

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task UpdateAsync_ConVehiculoInactivo_DevuelveNull()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001", activo: false));

        var result = await _repository.UpdateAsync(
            CrearVehiculo("vehiculo001", "AAA0001"));

        Assert.That(result, Is.Null);
    }

    // UPDATE STATUS

    [Test]
    public async Task UpdateEstado_ConVehiculoExistente_ActualizaEstado()
    {
        await AddVehiculosAsync(CrearVehiculo("vehiculo001", "AAA0001"));

        var result = await _repository.UpdateEstado(
            "vehiculo001", EstadoEnum.EnAlquiler);
        var stored = await _context.Vehiculos
            .AsNoTracking()
            .SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result?.Estado, Is.EqualTo(EstadoEnum.EnAlquiler));
            Assert.That(result?.UpdatedAt, Is.Not.Null);
            Assert.That(result?.Marca?.Nombre, Is.EqualTo("Volkswagen"));
            Assert.That(result?.Album, Is.Not.Null);
            Assert.That(stored.Estado, Is.EqualTo(EstadoEnum.EnAlquiler));
        });
    }

    [Test]
    public async Task UpdateEstado_ConVehiculoInexistente_DevuelveNull()
    {
        var result = await _repository.UpdateEstado(
            "no-existe", EstadoEnum.EnAlquiler);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task UpdateEstado_ConEstadoRetirado_RealizaBajaLogica()
    {
        await AddVehiculosAsync(CrearVehiculo("vehiculo001", "AAA0001"));

        var result = await _repository.UpdateEstado(
            "vehiculo001", EstadoEnum.Retirado);
        var stored = await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result?.Estado, Is.EqualTo(EstadoEnum.Retirado));
            Assert.That(result?.Activo, Is.False);
            Assert.That(result?.DeletedAt, Is.Not.Null);
            Assert.That(stored.Activo, Is.False);
            Assert.That(stored.DeletedAt, Is.Not.Null);
        });
    }

    // LOCK

    [Test]
    public async Task BloquearVehiculoAsync_ConVehiculoExistente_SeCompleta()
    {
        await AddVehiculosAsync(CrearVehiculo("vehiculo001", "AAA0001"));

        Assert.DoesNotThrowAsync(async () =>
            await _repository.BloquearVehiculoAsync("vehiculo001"));
    }

    // DELETE

    [Test]
    public async Task DeleteAsync_ConVehiculoExistente_RealizaBajaLogica()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001"));

        var result = await _repository.DeleteAsync("vehiculo001");

        var stored = await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(stored.Activo, Is.False);
            Assert.That(stored.DeletedAt, Is.Not.Null);
            Assert.That(stored.UpdatedAt, Is.Not.Null);
        });
    }

    [Test]
    public async Task DeleteAsync_ConVehiculoInexistente_DevuelveFalse()
    {
        var result = await _repository.DeleteAsync("no-existe");

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task DeleteAsync_ConVehiculoInactivo_DevuelveFalse()
    {
        await AddVehiculosAsync(
            CrearVehiculo("vehiculo001", "AAA0001", activo: false));

        var result = await _repository.DeleteAsync("vehiculo001");

        Assert.That(result, Is.False);
    }

    // NOTIFICACIONES

    [Test]
    public async Task CreateAsync_NotificaALosAdministradores()
    {
        var creado = await _repository.CreateAsync(CrearVehiculo("vehiculo001", "AAA0001"));

        VerificarNotificacion("Creado", creado.Id!);
    }

    [Test]
    public async Task UpdateAsync_NotificaALosAdministradores()
    {
        // Usamos el álbum que ya tiene guardado
        var existing = CrearVehiculo("vehiculo001", "AAA0001");
        await AddVehiculosAsync(existing);
        existing.Color = "Azul";

        await _repository.UpdateAsync(existing);

        VerificarNotificacion("Actualizado", "vehiculo001");
    }

    [Test]
    public async Task UpdateEstado_NotificaALosAdministradores()
    {
        await AddVehiculosAsync(CrearVehiculo("vehiculo001", "AAA0001"));

        await _repository.UpdateEstado("vehiculo001", EstadoEnum.EnAlquiler);

        VerificarNotificacion("Actualizado", "vehiculo001");
    }

    [Test]
    public async Task UpdateEstado_DentroDeUnaTransaccion_NoNotifica()
    {
        await AddVehiculosAsync(CrearVehiculo("vehiculo001", "AAA0001"));
        await using var transaccion = await _context.Database.BeginTransactionAsync();

        await _repository.UpdateEstado("vehiculo001", EstadoEnum.EnAlquiler);

        _notificationMock.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeleteAsync_NotificaConLaMatriculaOriginal()
    {
        await AddVehiculosAsync(CrearVehiculo("vehiculo001", "AAA0001"));

        await _repository.DeleteAsync("vehiculo001");

        VerificarNotificacion("Eliminado", "vehiculo001");
    }

    [Test]
    public async Task SiElVehiculoNoExiste_NoNotifica()
    {
        await _repository.UpdateAsync(CrearVehiculo("no-existe", "AAA0001"));
        await _repository.UpdateEstado("no-existe", EstadoEnum.EnAlquiler);
        await _repository.DeleteAsync("no-existe");

        _notificationMock.VerifyNoOtherCalls();
    }

    // HELPERS

    private void VerificarNotificacion(string accion, string id)
    {
        _notificationMock.Verify(
            x => x.NotifyAdminsAsync(It.Is<ResourceNotification<string>>(n =>
                n.Resource == "Vehiculo" &&
                n.Action == accion &&
                n.ResourceId == id &&
                n.Message!.Contains("AAA0001") &&
                !n.Message.Contains("ELIMINADO"))),
            Times.Once);
        _notificationMock.VerifyNoOtherCalls();
    }

    private async Task AddVehiculosAsync(params Vehiculo[] vehiculos)
    {
        await _context.Vehiculos.AddRangeAsync(vehiculos);
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();
    }

    private Vehiculo CrearVehiculo(
        string id,
        string matricula,
        bool activo = true)
    {
        return new Vehiculo
        {
            Id = id,
            Matricula = matricula,
            MarcaId = _marcaId,
            Modelo = "GOLF",
            Acriss = "ECMR",
            categoria = CategoriaEnum.Sedan,
            Concesionario_id = 1,
            precioPorDia = 50,
            Color = "Blanco",
            Combustible = CombustibleEnum.Gasolina,
            Maletero = 400,
            NumeroPlazas = 5,
            Autonomia = 600,
            AlbumId = 1,
            Album = new(),
            Estado = EstadoEnum.Disponible,
            UltimaRevision = DateTime.UtcNow,
            Activo = activo
        };
    }
}
