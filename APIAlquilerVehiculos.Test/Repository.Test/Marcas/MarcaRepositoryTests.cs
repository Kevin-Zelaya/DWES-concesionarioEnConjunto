using System;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Repositories.Marcas;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Repository.Test.Marcas;

/// <summary>
/// Tests de integración de <see cref="MarcaRepository"/> contra un PostgreSQL real (Testcontainers).
/// Cada test parte de una base de datos vacía (EnsureDeleted + EnsureCreated en el SetUp).
/// </summary>
[TestFixture]
[NonParallelizable]
public class MarcaRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private MarcaRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("marcas_test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        await _postgres.StartAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _context = new AppDbContext(options);

        await _context.Database.EnsureDeletedAsync();
        await _context.Database.EnsureCreatedAsync();

        _repository = new MarcaRepository(_context);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _context.DisposeAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _postgres.DisposeAsync();
    }

    // =========================
    // GetAllAsync
    // =========================

    [Test]
    public async Task GetAllAsync_ReturnsOnlyActiveMarcasOrderedById()
    {
        // Arrange: dos activas y una inactiva (borrado lógico)
        await AddMarcasAsync(CrearMarca("Seat"), CrearMarca("Kia"), CrearMarca("Lada", activo: false));

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.That(result.Select(m => m.Nombre), Is.EqualTo(new[] { "Seat", "Kia" }));
    }

    // =========================
    // GetPaginatedMarcasAsync
    // =========================

    // El repositorio lanza excepción si los parámetros no son válidos (el servicio lo valida antes)
    [TestCase(0, 5)]
    [TestCase(1, 0)]
    public void GetPaginatedMarcasAsync_WhenParametersAreInvalid_ThrowsArgumentException(int page, int size)
    {
        Assert.ThrowsAsync<ArgumentException>(
            async () => await _repository.GetPaginatedMarcasAsync(page, size));
    }

    [Test]
    public async Task GetPaginatedMarcasAsync_FirstPage_ReturnsItemsAndMetadata()
    {
        // Arrange
        await AddMarcasAsync(CrearMarca("A"), CrearMarca("B"), CrearMarca("C"), CrearMarca("X", activo: false));

        // Act
        var (items, count, totalPages, hasPrevious, hasNext) =
            await _repository.GetPaginatedMarcasAsync(1, 2);

        // Assert: la inactiva no cuenta → 3 marcas en 2 páginas
        Assert.Multiple(() =>
        {
            Assert.That(items.Select(m => m.Nombre), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(count, Is.EqualTo(3));
            Assert.That(totalPages, Is.EqualTo(2));
            Assert.That(hasPrevious, Is.False);
            Assert.That(hasNext, Is.True);
        });
    }

    [Test]
    public async Task GetPaginatedMarcasAsync_LastPage_HasPreviousButNoNext()
    {
        // Arrange
        await AddMarcasAsync(CrearMarca("A"), CrearMarca("B"), CrearMarca("C"));

        // Act
        var (items, _, _, hasPrevious, hasNext) = await _repository.GetPaginatedMarcasAsync(2, 2);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(items.Single().Nombre, Is.EqualTo("C"));
            Assert.That(hasPrevious, Is.True);
            Assert.That(hasNext, Is.False);
        });
    }

    // =========================
    // GetByIdAsync / GetByNombreAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenActive_ReturnsMarca()
    {
        // Arrange
        var marca = CrearMarca("Seat");
        await AddMarcasAsync(marca);

        // Act
        var result = await _repository.GetByIdAsync(marca.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Nombre, Is.EqualTo("Seat"));
    }

    [Test]
    public async Task GetByIdAsync_WhenInactive_ReturnsNull()
    {
        // Arrange
        var marca = CrearMarca("Seat", activo: false);
        await AddMarcasAsync(marca);

        // Act
        var result = await _repository.GetByIdAsync(marca.Id);

        // Assert: una marca dada de baja se comporta como si no existiera
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetByNombreAsync_WhenActive_ReturnsMarca()
    {
        // Arrange
        await AddMarcasAsync(CrearMarca("Seat"));

        // Act
        var result = await _repository.GetByNombreAsync("Seat");

        // Assert
        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public async Task GetByNombreAsync_WhenNotExists_ReturnsNull()
    {
        // Act
        var result = await _repository.GetByNombreAsync("NoExiste");

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_SetsAuditFieldsAndSaves()
    {
        // Arrange: aunque venga inactiva y con DeletedAt, el repositorio la crea activa
        var marca = CrearMarca("Seat", activo: false);
        marca.DeletedAt = DateTime.UtcNow;

        // Act
        var result = await _repository.CreateAsync(marca);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.Id, Is.GreaterThan(0));
            Assert.That(result.Activo, Is.True);
            Assert.That(result.DeletedAt, Is.Null);
            Assert.That(result.CreatedAt, Is.Not.Null);
            Assert.That(result.UpdatedAt, Is.Not.Null);
        });

        var saved = await _context.Marcas.AsNoTracking().FirstAsync(m => m.Id == result.Id);
        Assert.That(saved.Nombre, Is.EqualTo("Seat"));
    }

    // =========================
    // UpdateAsync
    // =========================

    [Test]
    public async Task UpdateAsync_WhenActive_UpdatesFields()
    {
        // Arrange
        var marca = CrearMarca("Seat");
        await AddMarcasAsync(marca);
        _context.ChangeTracker.Clear();

        var cambios = new Marca { Id = marca.Id, Nombre = "Cupra", Pais = "Spain", Wb = "https://cupra.es" };

        // Act
        var result = await _repository.UpdateAsync(cambios);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Nombre, Is.EqualTo("Cupra"));
            Assert.That(result.Pais, Is.EqualTo("Spain"));
            Assert.That(result.Wb, Is.EqualTo("https://cupra.es"));
            Assert.That(result.UpdatedAt, Is.Not.Null);
        });
    }

    [Test]
    public async Task UpdateAsync_WhenNotExists_ReturnsNull()
    {
        // Act
        var result = await _repository.UpdateAsync(new Marca { Id = 999, Nombre = "X" });

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenActive_MakesLogicalDelete()
    {
        // Arrange
        var marca = CrearMarca("Seat");
        await AddMarcasAsync(marca);

        // Act
        var result = await _repository.DeleteAsync(marca.Id);

        // Assert: no se borra la fila, solo se desactiva
        Assert.That(result, Is.True);

        // Marca tiene un filtro global (HasQueryFilter(m => m.Activo)): para ver la fila desactivada hay que saltarlo
        var saved = await _context.Marcas.IgnoreQueryFilters().AsNoTracking().FirstAsync(m => m.Id == marca.Id);
        Assert.Multiple(() =>
        {
            Assert.That(saved.Activo, Is.False);
            Assert.That(saved.DeletedAt, Is.Not.Null);
        });
    }

    [Test]
    public async Task DeleteAsync_WhenNotExists_ReturnsFalse()
    {
        // Act
        var result = await _repository.DeleteAsync(999);

        // Assert
        Assert.That(result, Is.False);
    }

    // =========================
    // Helpers
    // =========================

    private async Task AddMarcasAsync(params Marca[] marcas)
    {
        await _context.Marcas.AddRangeAsync(marcas);
        await _context.SaveChangesAsync();
    }

    private static Marca CrearMarca(string nombre, bool activo = true) => new()
    {
        Nombre = nombre,
        Pais = "España",
        Wb = $"https://{nombre.ToLower()}.es",
        Activo = activo,
        CreatedAt = DateTime.UtcNow
    };
}
