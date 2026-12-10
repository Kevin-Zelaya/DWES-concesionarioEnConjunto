using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

[TestFixture]
[NonParallelizable]
public class RecargoRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private RecargoRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("recargos_test")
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

        _repository = new RecargoRepository(_context);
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

    private static Recargo CrearRecargoValido()
    {
        return new Recargo
        {
            Nombre = "Conductor adicional",
            Descripcion = "Recargo por añadir un conductor adicional",
            TipoPrecio = TipoPrecio.Unico,
            Importe = 15m,
            Activa = true
        };
    }


    [Test]
    public async Task CreateAsync_WhenRecargoIsValid_SavesAndReturnsRecargo()
    {
        // Arrange
        var recargo = CrearRecargoValido();

        // Act
        var result = await _repository.CreateAsync(recargo);

        // Assert
        Assert.That(result.Id, Is.GreaterThan(0));

        var saved = await _context.Recargos
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == result.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.Nombre, Is.EqualTo(recargo.Nombre));
            Assert.That(saved.Descripcion, Is.EqualTo(recargo.Descripcion));
            Assert.That(saved.TipoPrecio, Is.EqualTo(recargo.TipoPrecio));
            Assert.That(saved.Importe, Is.EqualTo(recargo.Importe));
            Assert.That(saved.Activa, Is.True);
        });
    }

    [Test]
    public async Task GetByIdAsync_WhenRecargoExists_ReturnsRecargo()
    {
        // Arrange
        var recargo = CrearRecargoValido();

        _context.Recargos.Add(recargo);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(recargo.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(recargo.Id));
            Assert.That(result.Nombre, Is.EqualTo(recargo.Nombre));
            Assert.That(result.Importe, Is.EqualTo(recargo.Importe));
        });
    }

    [Test]
    public async Task GetByIdAsync_WhenRecargoDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.GetByIdAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetAllAsync_WhenRecargosExist_ReturnsAllRecargos()
    {
        // Arrange
        var recargo1 = CrearRecargoValido();

        var recargo2 = CrearRecargoValido();
        recargo2.Nombre = "Seguro adicional";

        _context.Recargos.AddRange(recargo1, recargo2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.That(result, Has.Count.EqualTo(2));

        Assert.That(
            result.Select(r => r.Nombre),
            Is.EquivalentTo(new[]
            {
                "Conductor adicional",
                "Seguro adicional"
            }));
    }

    [Test]
    public async Task GetAllAsync_WhenNoRecargosExist_ReturnsEmptyList()
    {
        // Arrange
        // La base de datos está vacía.

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task UpdateAsync_WhenRecargoExists_UpdatesAndReturnsRecargo()
    {
        // Arrange
        var recargo = CrearRecargoValido();

        _context.Recargos.Add(recargo);
        await _context.SaveChangesAsync();

        var updatedRecargo = new Recargo
        {
            Nombre = "Conductor adicional actualizado",
            Descripcion = "Nueva descripción",
            TipoPrecio = TipoPrecio.Diario,
            Importe = 25m,
            Activa = false
        };

        // Act
        var result = await _repository.UpdateAsync(
            recargo.Id,
            updatedRecargo);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(recargo.Id));
            Assert.That(result.Nombre, Is.EqualTo("Conductor adicional actualizado"));
            Assert.That(result.Descripcion, Is.EqualTo("Nueva descripción"));
            Assert.That(result.TipoPrecio, Is.EqualTo(TipoPrecio.Diario));
            Assert.That(result.Importe, Is.EqualTo(25m));
            Assert.That(result.Activa, Is.False);
        });

        var saved = await _context.Recargos
            .AsNoTracking()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == recargo.Id);

        Assert.That(saved, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(saved!.Nombre, Is.EqualTo("Conductor adicional actualizado"));
            Assert.That(saved.Importe, Is.EqualTo(25m));
            Assert.That(saved.Activa, Is.False);
        });
    }

    [Test]
    public async Task UpdateAsync_WhenRecargoDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;
        var recargo = CrearRecargoValido();

        // Act
        var result = await _repository.UpdateAsync(id, recargo);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task DeleteAsync_WhenRecargoExists_DeactivatesAndReturnsTrue()
    {
        // Arrange
        var recargo = CrearRecargoValido();

        _context.Recargos.Add(recargo);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.DeleteAsync(recargo.Id);

        // Assert
        Assert.That(result, Is.True);

        var saved = await _context.Recargos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == recargo.Id);

        Assert.That(saved, Is.Not.Null);
        Assert.That(saved!.Activa, Is.False);
    }

    [Test]
    public async Task DeleteAsync_WhenRecargoDoesNotExist_ReturnsFalse()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.DeleteAsync(id);

        // Assert
        Assert.That(result, Is.False);
    }

    
}