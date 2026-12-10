using System.Collections.Generic;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

[TestFixture]
[NonParallelizable]
public class PolizaRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private PolizaRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("polizas_test")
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

        _repository = new PolizaRepository(_context);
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

    private static Poliza CrearPolizaValida()
    {
        return new Poliza
        {
            Nombre = "Seguro a todo riesgo",
            Descripcion = "Cobertura completa del vehículo",
            IncrementoDiario = 15m,
            Activa = true
        };
    }

    // =========================
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_WhenPolizaIsValid_SavesAndReturnsPoliza()
    {
        // Arrange
        var poliza = CrearPolizaValida();

        // Act
        var result = await _repository.CreateAsync(poliza);

        // Assert
        Assert.That(result.Id, Is.GreaterThan(0));

        var saved = await _context.Polizas
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == result.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.Nombre, Is.EqualTo(poliza.Nombre));
            Assert.That(saved.Descripcion, Is.EqualTo(poliza.Descripcion));
            Assert.That(saved.IncrementoDiario, Is.EqualTo(poliza.IncrementoDiario));
            Assert.That(saved.Activa, Is.True);
        });
    }

    // =========================
    // GetByIdAsync
    // =========================

    [Test]
    public async Task GetByIdAsync_WhenPolizaExists_ReturnsPoliza()
    {
        // Arrange
        var poliza = CrearPolizaValida();

        _context.Polizas.Add(poliza);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(poliza.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(poliza.Id));
            Assert.That(result.Nombre, Is.EqualTo(poliza.Nombre));
            Assert.That(result.IncrementoDiario, Is.EqualTo(poliza.IncrementoDiario));
        });
    }

    [Test]
    public async Task GetByIdAsync_WhenPolizaDoesNotExist_ReturnsNull()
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
    public async Task GetAllAsync_WhenPolizasExist_ReturnsAllPolizas()
    {
        // Arrange
        var polizas = new List<Poliza>
        {
            CrearPolizaValida(),
            new()
            {
                Nombre = "Seguro básico",
                Descripcion = "Cobertura básica del vehículo",
                IncrementoDiario = 5m,
                Activa = true
            }
        };

        _context.Polizas.AddRange(polizas);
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
    public async Task UpdateAsync_WhenPolizaExists_UpdatesPoliza()
    {
        // Arrange
        var poliza = CrearPolizaValida();

        _context.Polizas.Add(poliza);
        await _context.SaveChangesAsync();

        var updatedPoliza = new Poliza
        {
            Nombre = "Seguro premium",
            Descripcion = "Cobertura premium del vehículo",
            IncrementoDiario = 25m,
            Activa = false
        };

        // Act
        var result = await _repository.UpdateAsync(
            poliza.Id,
            updatedPoliza);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Nombre, Is.EqualTo("Seguro premium"));
            Assert.That(result.Descripcion, Is.EqualTo("Cobertura premium del vehículo"));
            Assert.That(result.IncrementoDiario, Is.EqualTo(25m));
            Assert.That(result.Activa, Is.False);
        });

        var saved = await _context.Polizas
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == poliza.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Nombre, Is.EqualTo("Seguro premium"));
    }

    [Test]
    public async Task UpdateAsync_WhenPolizaDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;
        var poliza = CrearPolizaValida();

        // Act
        var result = await _repository.UpdateAsync(id, poliza);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenPolizaExists_DeactivatesPoliza()
    {
        // Arrange
        var poliza = CrearPolizaValida();

        _context.Polizas.Add(poliza);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.DeleteAsync(poliza.Id);

        // Assert
        Assert.That(result, Is.True);

        var saved = await _context.Polizas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == poliza.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Activa, Is.False);
    }

    [Test]
    public async Task DeleteAsync_WhenPolizaDoesNotExist_ReturnsFalse()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.DeleteAsync(id);

        // Assert
        Assert.That(result, Is.False);
    }
}