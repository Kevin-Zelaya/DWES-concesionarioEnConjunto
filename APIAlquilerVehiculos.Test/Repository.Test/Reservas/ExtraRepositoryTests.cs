using System.Collections.Generic;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models.Enums;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

[TestFixture]
[NonParallelizable]
public class ExtraRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private ExtraRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("extras_test")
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

        _repository = new ExtraRepository(_context);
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
    // Helpers
    // =========================

    private static Extra CrearExtraValido()
    {
        return new Extra
        {
            Nombre = "GPS",
            Descripcion = "Sistema de navegación GPS",
            Precio = 5m,
            TipoPrecio = TipoPrecio.Diario,
            Activa = true
        };
    }

    // =========================
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_WhenExtraIsValid_SavesAndReturnsExtra()
    {
        // Arrange
        var extra = CrearExtraValido();

        // Act
        var result = await _repository.CreateAsync(extra);

        // Assert
        Assert.That(result.Id, Is.GreaterThan(0));

        var saved = await _context.Extras
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == result.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.Nombre, Is.EqualTo(extra.Nombre));
            Assert.That(saved.Descripcion, Is.EqualTo(extra.Descripcion));
            Assert.That(saved.Precio, Is.EqualTo(extra.Precio));
            Assert.That(saved.TipoPrecio, Is.EqualTo(extra.TipoPrecio));
            Assert.That(saved.Activa, Is.True);
        });
    }

    // =========================
    // GetByIdAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenExtraExists_ReturnsExtra()
    {
        // Arrange
        var extra = CrearExtraValido();

        _context.Extras.Add(extra);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(extra.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(extra.Id));
            Assert.That(result.Nombre, Is.EqualTo(extra.Nombre));
            Assert.That(result.Precio, Is.EqualTo(extra.Precio));
            Assert.That(result.TipoPrecio, Is.EqualTo(extra.TipoPrecio));
        });
    }

    [Test]
    public async Task GetByIdAsync_WhenExtraDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.GetByIdAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // GetAllAsync
    // =========================

    [Test]
    public async Task GetAllAsync_WhenExtrasExist_ReturnsAllExtras()
    {
        // Arrange
        var extras = new List<Extra>
        {
            CrearExtraValido(),
            new()
            {
                Nombre = "Silla infantil",
                Descripcion = "Silla de seguridad infantil",
                Precio = 8m,
                TipoPrecio = TipoPrecio.Diario,
                Activa = true
            }
        };

        _context.Extras.AddRange(extras);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));
    }

    // =========================
    // UpdateAsync
    // =========================

    [Test]
    public async Task UpdateAsync_WhenExtraExists_UpdatesExtra()
    {
        // Arrange
        var extra = CrearExtraValido();

        _context.Extras.Add(extra);
        await _context.SaveChangesAsync();

        var updatedExtra = new Extra
        {
            Nombre = "GPS Premium",
            Descripcion = "Sistema de navegación avanzado",
            Precio = 10m,
            TipoPrecio = TipoPrecio.Diario,
            Activa = false
        };

        // Act
        var result = await _repository.UpdateAsync(
            extra.Id,
            updatedExtra);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Nombre, Is.EqualTo("GPS Premium"));
            Assert.That(result.Descripcion, Is.EqualTo("Sistema de navegación avanzado"));
            Assert.That(result.Precio, Is.EqualTo(10m));
            Assert.That(result.TipoPrecio, Is.EqualTo(TipoPrecio.Diario));
            Assert.That(result.Activa, Is.False);
        });

        var saved = await _context.Extras
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => e.Id == extra.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Nombre, Is.EqualTo("GPS Premium"));
    }

    [Test]
    public async Task UpdateAsync_WhenExtraDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;
        var extra = CrearExtraValido();

        // Act
        var result = await _repository.UpdateAsync(id, extra);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenExtraExists_DeactivatesExtra()
    {
        // Arrange
        var extra = CrearExtraValido();

        _context.Extras.Add(extra);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.DeleteAsync(extra.Id);

        // Assert
        Assert.That(result, Is.True);

        var saved = await _context.Extras
            .IgnoreQueryFilters()
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => e.Id == extra.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Activa, Is.False);
    }

    [Test]
    public async Task DeleteAsync_WhenExtraDoesNotExist_ReturnsFalse()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.DeleteAsync(id);

        // Assert
        Assert.That(result, Is.False);
    }
}