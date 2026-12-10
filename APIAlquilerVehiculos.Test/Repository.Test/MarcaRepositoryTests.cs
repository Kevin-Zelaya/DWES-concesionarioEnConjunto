
using System;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Repositories.Marcas;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Repositories.Marcas;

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
            .WithImage("postgres:16-alpine")
            .Build();

        await _postgres.StartAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
    }

    [SetUp]
    public async Task SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        _context = new AppDbContext(options);

        // Limpiar los datos anteriores, incluidas las marcas inactivas.
        await _context.Marcas
            .IgnoreQueryFilters()
            .ExecuteDeleteAsync();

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

    // Método auxiliar para crear marcas de prueba.
    private static Marca CrearMarca(
        string nombre,
        string pais = "España",
        string wb = "https://www.ejemplo.com",
        bool activo = true)
    {
        return new Marca
        {
            Nombre = nombre,
            Pais = pais,
            Wb = wb,
            Activo = activo,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = null
        };
    }

    // GET ALL

    [Test]
    public async Task GetAllAsync_DebeDevolverSoloMarcasActivasOrdenadasPorId()
    {
        _context.Marcas.AddRange(
            CrearMarca("Toyota"),
            CrearMarca("BMW"),
            CrearMarca("MarcaInactiva", activo: false)
        );

        await _context.SaveChangesAsync();

        var resultado = await _repository.GetAllAsync();

        Assert.That(resultado, Has.Count.EqualTo(2));
        Assert.That(resultado.All(m => m.Activo), Is.True);

        Assert.That(
            resultado.Select(m => m.Nombre).ToList(),
            Is.EqualTo(new[] { "Toyota", "BMW" })
        );

        Assert.That(
            resultado.Select(m => m.Id).ToList(),
            Is.Ordered.Ascending
        );
    }

    // GET PAGINATED

    [Test]
    public async Task GetPaginatedMarcasAsync_DebeDevolverLaPaginaSolicitada()
    {
        _context.Marcas.AddRange(
            CrearMarca("Toyota"),
            CrearMarca("BMW"),
            CrearMarca("Audi"),
            CrearMarca("Seat"),
            CrearMarca("MarcaInactiva", activo: false)
        );

        await _context.SaveChangesAsync();

        var resultado = await _repository.GetPaginatedMarcasAsync(1, 2);

        Assert.That(resultado.items, Has.Count.EqualTo(2));
        Assert.That(resultado.count, Is.EqualTo(4));
        Assert.That(resultado.totalPages, Is.EqualTo(2));
        Assert.That(resultado.HasPreviousPage, Is.False);
        Assert.That(resultado.HasNextPage, Is.True);

        Assert.That(
            resultado.items.Select(m => m.Id).ToList(),
            Is.Ordered.Ascending
        );
    }

    [Test]
    public async Task GetPaginatedMarcasAsync_DebeIndicarCorrectamenteLaSegundaPagina()
    {
        _context.Marcas.AddRange(
            CrearMarca("Toyota"),
            CrearMarca("BMW"),
            CrearMarca("Audi")
        );

        await _context.SaveChangesAsync();

        var resultado = await _repository.GetPaginatedMarcasAsync(2, 2);

        Assert.That(resultado.items, Has.Count.EqualTo(1));
        Assert.That(resultado.count, Is.EqualTo(3));
        Assert.That(resultado.totalPages, Is.EqualTo(2));
        Assert.That(resultado.HasPreviousPage, Is.True);
        Assert.That(resultado.HasNextPage, Is.False);
    }

    [TestCase(0, 10)]
    [TestCase(-1, 10)]
    [TestCase(1, 0)]
    [TestCase(1, -1)]
    public void GetPaginatedMarcasAsync_ConParametrosInvalidos_DebeLanzarExcepcion(
        int pageNumber,
        int pageSize)
    {
        Assert.ThrowsAsync<ArgumentException>(
            async () => await _repository.GetPaginatedMarcasAsync(
                pageNumber,
                pageSize
            )
        );
    }

    // GET BY ID

    [Test]
    public async Task GetByIdAsync_SiExisteYEstaActiva_DebeDevolverLaMarca()
    {
        var marca = CrearMarca("Toyota");

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var resultado = await _repository.GetByIdAsync(marca.Id);

        Assert.That(resultado, Is.Not.Null);
        Assert.That(resultado!.Id, Is.EqualTo(marca.Id));
        Assert.That(resultado.Nombre, Is.EqualTo("Toyota"));
    }

    [Test]
    public async Task GetByIdAsync_SiNoExiste_DebeDevolverNull()
    {
        var resultado = await _repository.GetByIdAsync(999);

        Assert.That(resultado, Is.Null);
    }

    [Test]
    public async Task GetByIdAsync_SiLaMarcaEstaInactiva_DebeDevolverNull()
    {
        var marca = CrearMarca("Toyota", activo: false);

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var resultado = await _repository.GetByIdAsync(marca.Id);

        Assert.That(resultado, Is.Null);
    }

    // GET BY NOMBRE

    [Test]
    public async Task GetByNombreAsync_SiExisteYEstaActiva_DebeDevolverLaMarca()
    {
        var marca = CrearMarca("Toyota");

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var resultado = await _repository.GetByNombreAsync("Toyota");

        Assert.That(resultado, Is.Not.Null);
        Assert.That(resultado!.Nombre, Is.EqualTo("Toyota"));
    }

    [Test]
    public async Task GetByNombreAsync_SiNoExiste_DebeDevolverNull()
    {
        var resultado = await _repository.GetByNombreAsync("Ferrari");

        Assert.That(resultado, Is.Null);
    }

    [Test]
    public async Task GetByNombreAsync_SiEstaInactiva_DebeDevolverNull()
    {
        var marca = CrearMarca("Toyota", activo: false);

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var resultado = await _repository.GetByNombreAsync("Toyota");

        Assert.That(resultado, Is.Null);
    }

    // CREATE

    [Test]
    public async Task CreateAsync_DebeGuardarLaMarcaYAsignarSusValoresIniciales()
    {
        var marca = new Marca
        {
            Nombre = "Toyota",
            Pais = "Japón",
            Wb = "https://www.toyota.com",
            Activo = false,
            DeletedAt = DateTime.UtcNow
        };

        var antes = DateTime.UtcNow;

        var resultado = await _repository.CreateAsync(marca);

        var despues = DateTime.UtcNow;

        Assert.That(resultado.Id, Is.GreaterThan(0));
        Assert.That(resultado.Nombre, Is.EqualTo("Toyota"));
        Assert.That(resultado.Pais, Is.EqualTo("Japón"));
        Assert.That(resultado.Wb, Is.EqualTo("https://www.toyota.com"));

        Assert.That(resultado.Activo, Is.True);
        Assert.That(resultado.DeletedAt, Is.Null);

        Assert.That(resultado.CreatedAt, Is.InRange(antes, despues));
        Assert.That(resultado.UpdatedAt, Is.InRange(antes, despues));

        var marcaGuardada = await _context.Marcas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == resultado.Id);

        Assert.That(marcaGuardada, Is.Not.Null);
        Assert.That(marcaGuardada!.Activo, Is.True);
        Assert.That(marcaGuardada.DeletedAt, Is.Null);
    }

    // UPDATE

   
    [Test]
    public async Task UpdateAsync_SiExiste_DebeActualizarLosDatos()
    {
        var marca = CrearMarca("Toyota");

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var fechaLimite = DateTime.UtcNow.AddSeconds(-1);

        var marcaActualizada = new Marca
        {
            Id = marca.Id,
            Nombre = "Toyota Actualizada",
            Pais = "Japón",
            Wb = "https://www.toyota.es"
        };

        var resultado = await _repository.UpdateAsync(marcaActualizada);

        var fechaFinal = DateTime.UtcNow.AddSeconds(1);

        Assert.That(resultado, Is.Not.Null);
        Assert.That(resultado!.Nombre, Is.EqualTo("Toyota Actualizada"));
        Assert.That(resultado.Pais, Is.EqualTo("Japón"));
        Assert.That(resultado.Wb, Is.EqualTo("https://www.toyota.es"));
        Assert.That(resultado.Activo, Is.True);

        Assert.That(
            resultado.UpdatedAt,
            Is.InRange(fechaLimite, fechaFinal)
        );

        var marcaGuardada = await _context.Marcas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == marca.Id);

        Assert.That(marcaGuardada, Is.Not.Null);
        Assert.That(marcaGuardada!.Nombre, Is.EqualTo("Toyota Actualizada"));
        Assert.That(marcaGuardada.Pais, Is.EqualTo("Japón"));
        Assert.That(marcaGuardada.Wb, Is.EqualTo("https://www.toyota.es"));
    }


    [Test]
    public async Task UpdateAsync_SiNoExiste_DebeDevolverNull()
    {
        var marca = new Marca
        {
            Id = 999,
            Nombre = "Marca inexistente",
            Pais = "España",
            Wb = "https://www.ejemplo.com"
        };

        var resultado = await _repository.UpdateAsync(marca);

        Assert.That(resultado, Is.Null);
    }

    [Test]
    public async Task UpdateAsync_SiEstaInactiva_DebeDevolverNull()
    {
        var marca = CrearMarca("Toyota", activo: false);

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var marcaActualizada = new Marca
        {
            Id = marca.Id,
            Nombre = "Toyota Actualizada",
            Pais = "Japón",
            Wb = "https://www.toyota.es"
        };

        var resultado = await _repository.UpdateAsync(marcaActualizada);

        Assert.That(resultado, Is.Null);
    }

    // DELETE LÓGICO
  
    [Test]
    public async Task DeleteAsync_SiExiste_DebeRealizarBorradoLogico()
    {
        var marca = CrearMarca("Toyota");

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var fechaLimite = DateTime.UtcNow.AddSeconds(-1);

        var resultado = await _repository.DeleteAsync(marca.Id);

        var fechaFinal = DateTime.UtcNow.AddSeconds(1);

        Assert.That(resultado, Is.True);

        var marcaGuardada = await _context.Marcas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == marca.Id);

        Assert.That(marcaGuardada, Is.Not.Null);
        Assert.That(marcaGuardada!.Activo, Is.False);
        Assert.That(marcaGuardada.DeletedAt, Is.Not.Null);

        Assert.That(
            marcaGuardada.UpdatedAt,
            Is.InRange(fechaLimite, fechaFinal)
        );

        Assert.That(
            marcaGuardada.DeletedAt!.Value,
            Is.InRange(fechaLimite, fechaFinal)
        );
    }


    [Test]
    public async Task DeleteAsync_SiNoExiste_DebeDevolverFalse()
    {
        var resultado = await _repository.DeleteAsync(999);

        Assert.That(resultado, Is.False);
    }

    [Test]
    public async Task DeleteAsync_SiYaEstaInactiva_DebeDevolverFalse()
    {
        var marca = CrearMarca("Toyota", activo: false);

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        var resultado = await _repository.DeleteAsync(marca.Id);

        Assert.That(resultado, Is.False);
    }
}
