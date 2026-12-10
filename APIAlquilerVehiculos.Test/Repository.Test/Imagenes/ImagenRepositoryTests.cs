using System;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Repositories.ImagenRepository;
using APIAlquilerVehiculos.storage;
using CSharpFunctionalExtensions;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Test.Repository.Test.Imagenes;

/// <summary>
/// Tests de integración de <see cref="ImagenRepository"/>.
/// La base de datos es un PostgreSQL real (Testcontainers) y el almacenamiento de ficheros
/// (<see cref="IStorageService"/>) es un mock, porque no queremos tocar el disco.
/// </summary>
/// <remarks>
/// Ojo: <c>Album.Active</c> e <c>Imagen.Active</c> tienen <c>HasDefaultValue(true)</c> en la configuración.
/// Si insertamos con <c>Active = false</c>, EF no envía el valor (es el "por defecto" de bool) y PostgreSQL
/// pone <c>true</c>. Por eso, para tener un álbum inactivo, lo creamos activo y luego lo desactivamos.
/// </remarks>
[TestFixture]
[NonParallelizable]
public class ImagenRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private Mock<IStorageService> _storageMock = null!;
    private ImagenRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("imagenes_test")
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

        _storageMock = new Mock<IStorageService>();

        // GetRelativePath construye la ruta pública del fichero; aquí la simulamos
        _storageMock
            .Setup(s => s.GetRelativePath(It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string file, string folder) => $"/{folder}/{file}");

        _storageMock
            .Setup(s => s.DeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(Result.Success<bool, DomainError>(true));

        _repository = new ImagenRepository(_context, _storageMock.Object);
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
    // CreateAlbumAsync / GetAlbumByIdAsync
    // =========================

    [Test]
    public async Task CrearAlbumAsync_CreaAlbumActivoYLoDevuelve()
    {
        // Act
        var album = await _repository.CreateAlbumAsync();

        // Assert
        Assert.That(album, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(album!.Id, Is.GreaterThan(0));
            Assert.That(album.Active, Is.True);
            Assert.That(album.DeletedAt, Is.Null);
        });
    }

    [Test]
    public async Task ObtenerAlbumPorIdAsync_CuandoEstaActivo_DevuelveSoloImagenesActivas()
    {
        // Arrange: un álbum con una imagen activa y otra desactivada
        var album = await CrearAlbumConImagenesAsync("activa.jpg", "borrada.jpg");
        album.Imagenes.Single(i => i.FileName == "borrada.jpg").Active = false;
        await _context.SaveChangesAsync();
        _context.ChangeTracker.Clear();

        // Act
        var result = await _repository.GetAlbumByIdAsync(album.Id);

        // Assert: el Include filtrado solo trae las imágenes activas
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Imagenes.Select(i => i.FileName), Is.EqualTo(new[] { "activa.jpg" }));
    }

    [Test]
    public async Task ObtenerAlbumPorIdAsync_CuandoNoExiste_DevuelveNull()
    {
        // Act
        var result = await _repository.GetAlbumByIdAsync(999);

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // DeleteAlbumAsync
    // =========================

    [Test]
    public async Task EliminarAlbumAsync_CuandoEstaActivo_DesactivaAlbumEImagenes()
    {
        // Arrange
        var album = await CrearAlbumConImagenesAsync("a.jpg", "b.jpg");

        // Act
        var result = await _repository.DeleteAlbumAsync(album.Id);

        // Assert: borrado lógico en cascada (álbum + todas sus imágenes)
        Assert.That(result, Is.True);

        _context.ChangeTracker.Clear();
        var saved = await _context.Albums.Include(a => a.Imagenes).FirstAsync(a => a.Id == album.Id);

        Assert.Multiple(() =>
        {
            Assert.That(saved.Active, Is.False);
            Assert.That(saved.DeletedAt, Is.Not.Null);
            Assert.That(saved.Imagenes.All(i => !i.Active && i.DeletedAt != null), Is.True);
        });
    }

    [Test]
    public async Task EliminarAlbumAsync_CuandoNoExiste_DevuelveFalse()
    {
        // Act
        var result = await _repository.DeleteAlbumAsync(999);

        // Assert
        Assert.That(result, Is.False);
    }

    // =========================
    // GetImagenByIdAsync
    // =========================

    [Test]
    public async Task ObtenerImagenPorIdAsync_CuandoEstaActiva_DevuelveImagen()
    {
        // Arrange
        var album = await CrearAlbumConImagenesAsync("a.jpg");
        var imagenId = album.Imagenes[0].Id;

        // Act
        var result = await _repository.GetImagenByIdAsync(imagenId);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.FileName, Is.EqualTo("a.jpg"));
    }

    [Test]
    public async Task ObtenerImagenPorIdAsync_CuandoNoExiste_DevuelveNull()
    {
        // Act
        var result = await _repository.GetImagenByIdAsync(Guid.NewGuid());

        // Assert
        Assert.That(result, Is.Null);
    }

    // =========================
    // AddImagenAsync
    // =========================

    [Test]
    public async Task AnadirImagenAsync_CuandoAlbumEsActivo_AnadeImagenConRutaRelativa()
    {
        // Arrange
        var album = await _repository.CreateAlbumAsync();

        // Act
        var result = await _repository.AddImagenAsync("coche.jpg", album!.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.FileName, Is.EqualTo("coche.jpg"));
            Assert.That(result.AlbumId, Is.EqualTo(album.Id));
            Assert.That(result.Active, Is.True);
        });

        _storageMock.Verify(s => s.GetRelativePath(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task AnadirImagenAsync_CuandoAlbumNoExiste_DevuelveNull()
    {
        // Act
        var result = await _repository.AddImagenAsync("coche.jpg", 999);

        // Assert
        Assert.That(result, Is.Null);
        _storageMock.Verify(s => s.GetRelativePath(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // =========================
    // DeleteImagenAsync
    // =========================

    [Test]
    public async Task EliminarImagenAsync_CuandoAlbumEImagenExisten_EliminaFicheroYBorraImagen()
    {
        // Arrange
        var album = await CrearAlbumConImagenesAsync("a.jpg", "b.jpg");
        var imagenId = album.Imagenes.Single(i => i.FileName == "a.jpg").Id;

        // Act
        var result = await _repository.DeleteImagenAsync(imagenId, album.Id);

        // Assert: se borra el fichero físico y la imagen sale del álbum
        Assert.That(result, Is.True);
        _storageMock.Verify(s => s.DeleteFileAsync("a.jpg"), Times.Once);

        _context.ChangeTracker.Clear();
        var saved = await _context.Albums.Include(a => a.Imagenes).FirstAsync(a => a.Id == album.Id);
        Assert.That(saved.Imagenes.Select(i => i.FileName), Is.EqualTo(new[] { "b.jpg" }));
    }

    [Test]
    public async Task EliminarImagenAsync_CuandoAlbumNoExiste_DevuelveFalse()
    {
        // Act
        var result = await _repository.DeleteImagenAsync(Guid.NewGuid(), 999);

        // Assert
        Assert.That(result, Is.False);
        _storageMock.Verify(s => s.DeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task EliminarImagenAsync_CuandoImagenNoExiste_DevuelveFalse()
    {
        // Arrange: el álbum existe, pero la imagen no
        var album = await _repository.CreateAlbumAsync();

        // Act
        var result = await _repository.DeleteImagenAsync(Guid.NewGuid(), album!.Id);

        // Assert
        Assert.That(result, Is.False);
        _storageMock.Verify(s => s.DeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    // =========================
    // Helpers
    // =========================

    /// <summary>
    /// Guarda un álbum activo con una imagen activa por cada nombre de fichero.
    /// </summary>
    private async Task<Album> CrearAlbumConImagenesAsync(params string[] ficheros)
    {
        var ahora = DateTime.UtcNow;

        var album = new Album
        {
            Active = true,
            CreatedAt = ahora,
            UpdatedAt = ahora,
            Imagenes = ficheros.Select(f => new Imagen
            {
                FileName = f,
                Active = true,
                CreatedAt = ahora,
                UpdatedAt = ahora
            }).ToList()
        };

        await _context.Albums.AddAsync(album);
        await _context.SaveChangesAsync();

        return album;
    }
}