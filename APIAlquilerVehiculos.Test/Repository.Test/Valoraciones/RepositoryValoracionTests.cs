using System;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.ratings.models;
using APIAlquilerVehiculos.ratings.repository;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Repository.Test.Valoraciones;

/// <summary>
/// Tests de integración de <see cref="RepositoryValoracion"/> contra PostgreSQL (Testcontainers).
/// </summary>
/// <remarks>
/// Una valoración necesita un cliente, un vehículo y una reserva (claves foráneas obligatorias),
/// así que el SetUp los crea una vez por test.
/// IMPORTANTE: algunos tests documentan el comportamiento ACTUAL del repositorio, que tiene fallos
/// (ver los comentarios "BUG"). Si se corrige el repositorio, hay que actualizar esos tests.
/// </remarks>
[TestFixture]
[NonParallelizable]
public class RepositoryValoracionTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private RepositoryValoracion _repository = null!;

    private Cliente _cliente = null!;
    private Vehiculo _vehiculo = null!;
    private Reserva _reserva = null!;
    private int _contadorReservas;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("valoraciones_test")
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

        await CrearDatosRelacionadosAsync();

        _repository = new RepositoryValoracion(_context);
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
    // CreateAsync
    // =========================

    [Test]
    public async Task CreateAsync_FillsDatesAndActive_ButPostgresRejectsLocalDateTime()
    {
        // Arrange
        var valoracion = CrearValoracion(5);

        // Act + Assert
        // BUG: CreateAsync usa DateTime.Now (Kind = Local). Npgsql solo admite fechas UTC en columnas
        // "timestamp with time zone", así que SaveChangesAsync siempre falla. Debería usar DateTime.UtcNow.
        Assert.ThrowsAsync<DbUpdateException>(async () => await _repository.CreateAsync(valoracion));

        // Antes de fallar, el método sí ha rellenado los campos de auditoría
        Assert.Multiple(() =>
        {
            Assert.That(valoracion.Activo, Is.True);
            Assert.That(valoracion.Createdfecha, Is.Not.Null);
            Assert.That(valoracion.Createdfecha!.Value.Kind, Is.EqualTo(DateTimeKind.Local));
        });
    }

    // =========================
    // GetAllAsync
    // =========================

    [Test]
    public async Task GetAllAsync_ReturnsOnlyActiveValoraciones()
    {
        // Arrange: una activa y otra ya borrada lógicamente.
        // (Como CreateAsync no funciona con PostgreSQL, las insertamos directamente con el contexto)
        var activa = await GuardarValoracionAsync(4);
        var inactiva = await GuardarValoracionAsync(1, activo: false);

        // Act
        var result = await _repository.GetAllAsync<Valoracion>();

        // Assert
        Assert.That(result.Select(v => v.Id), Is.EqualTo(new[] { activa.Id }));
        Assert.That(result.Select(v => v.Id), Does.Not.Contain(inactiva.Id));
    }

    // =========================
    // GetIdAsync
    // =========================

    [Test]
    public async Task GetIdAsync_WhenActiveValoracionExists_ReturnsIt()
    {
        // Arrange
        var creada = await GuardarValoracionAsync(3);

        // Act
        // BUG: el método ignora el parámetro id y devuelve la PRIMERA valoración activa.
        // Por eso se pasa cualquier id y aun así devuelve la valoración.
        var result = await _repository.GetIdAsync("id-que-no-existe");

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Id, Is.EqualTo(creada.Id));
    }

    [Test]
    public async Task GetIdAsync_WhenNoActiveValoracion_ReturnsNull()
    {
        // Act
        var result = await _repository.GetIdAsync("cualquiera");

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // UpdateAsync
    // =========================

    [Test]
    public async Task UpdateAsync_WhenActiveValoracionExists_ReturnsNull()
    {
        // Arrange
        var creada = await GuardarValoracionAsync(2);

        // Act
        // BUG: la condición está invertida ("if (response != null) return null;"):
        // si la valoración existe, el método devuelve null y NO actualiza nada.
        var result = await _repository.UpdateAsync(creada);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public void UpdateAsync_WhenNoActiveValoracion_ThrowsNullReferenceException()
    {
        // Act + Assert
        // BUG: por la misma condición invertida, si NO existe ninguna valoración activa
        // el método sigue adelante y accede a "response.Createdfecha" con response == null.
        Assert.ThrowsAsync<NullReferenceException>(
            async () => await _repository.UpdateAsync(CrearValoracion(1)));
    }

    // =========================
    // DeleteAsync
    // =========================

    [Test]
    public async Task DeleteAsync_WhenActive_MakesLogicalDelete()
    {
        // Arrange
        var creada = await GuardarValoracionAsync(5);

        // Act
        var result = await _repository.DeleteAsync(creada.Id);

        // Assert
        Assert.That(result, Is.True);

        var saved = await _context.Valoraciones.AsNoTracking().FirstAsync(v => v.Id == creada.Id);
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
        var result = await _repository.DeleteAsync("no-existe");

        // Assert
        Assert.That(result, Is.False);
    }

    // =========================
    // Helpers
    // =========================

    private Valoracion CrearValoracion(int puntuacion) => new()
    {
        Puntuacion = puntuacion,
        Texto = "Muy buen coche",
        ReservaId = _reserva.Id,
        Cliente = _cliente,
        Vehiculo = _vehiculo
    };

    /// <summary>
    /// Inserta una valoración directamente con el contexto (con fechas UTC), sin pasar por el repositorio.
    /// La relación Reserva–Valoración es 1:1 (índice único en ReservaId), así que cada valoración
    /// necesita su propia reserva.
    /// </summary>
    private async Task<Valoracion> GuardarValoracionAsync(int puntuacion, bool activo = true)
    {
        var reserva = new Reserva
        {
            CodigoRefencia = $"VLR{++_contadorReservas:000}",
            ClienteId = _cliente.Id,
            VehiculoId = _vehiculo.Id,
            Categoria = CategoriaEnum.Coupe,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(2026, 11, 10, 10, 0, 0, DateTimeKind.Utc),
            FechaDevolucion = new DateTime(2026, 11, 12, 10, 0, 0, DateTimeKind.Utc),
            Estado = Estado.Finalizada,
            PrecioTotal = 70m
        };
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var valoracion = new Valoracion
        {
            Puntuacion = puntuacion,
            Texto = "Valoración de prueba",
            ReservaId = reserva.Id,
            Cliente = _cliente,
            Vehiculo = _vehiculo,
            Createdfecha = DateTime.UtcNow,
            UpdateFecha = DateTime.UtcNow,
            Activo = activo
        };
        _context.Valoraciones.Add(valoracion);
        await _context.SaveChangesAsync();

        return valoracion;
    }

    /// <summary>
    /// Crea cliente, marca, vehículo (con su álbum) y una reserva, que son las dependencias de una valoración.
    /// </summary>
    private async Task CrearDatosRelacionadosAsync()
    {
        _cliente = new Cliente
        {
            Usuario = new Usuario
            {
                UserName = "valoracion@test.local",
                NormalizedUserName = "VALORACION@TEST.LOCAL",
                Email = "valoracion@test.local",
                NormalizedEmail = "VALORACION@TEST.LOCAL",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            },
            Nombre = "Cliente",
            Apellidos = "Valorador",
            FechaNacimiento = new DateTime(1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
            Dni = "12345678Z",
            NumeroPermisoConducir = "X1234567",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActivo = true
        };

        var marca = new Marca { Nombre = "Toyota", Wb = "https://toyota.es", Pais = "Japón", Activo = true };

        _context.Clientes.Add(_cliente);
        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync();

        _vehiculo = new Vehiculo
        {
            Matricula = "1234ABC",
            MarcaId = marca.Id,
            Modelo = "Corolla",
            Acriss = "CDMR",
            categoria = CategoriaEnum.Coupe,
            Concesionario_id = 1,
            precioPorDia = 35m,
            Color = "Blanco",
            Combustible = CombustibleEnum.Gasolina,
            Maletero = 400,
            NumeroPlazas = 5,
            Autonomia = 600,
            Album = new Album { Active = true, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow },
            Estado = EstadoEnum.Disponible,
            UltimaRevision = DateTime.UtcNow,
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Vehiculos.Add(_vehiculo);
        await _context.SaveChangesAsync();

        _reserva = new Reserva
        {
            CodigoRefencia = "VAL001",
            ClienteId = _cliente.Id,
            VehiculoId = _vehiculo.Id,
            Categoria = CategoriaEnum.Coupe,
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
            FechaDevolucion = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc),
            Estado = Estado.Finalizada,
            PrecioTotal = 70m
        };

        _context.Reservas.Add(_reserva);
        await _context.SaveChangesAsync();
    }
}
