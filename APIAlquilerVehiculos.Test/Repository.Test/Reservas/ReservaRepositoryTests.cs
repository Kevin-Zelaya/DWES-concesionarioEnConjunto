using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace APIAlquilerVehiculos.Tests.Repositories;

[TestFixture]
[NonParallelizable]
public class ReservaRepositoryTests
{
    private PostgreSqlContainer _postgres = null!;
    private AppDbContext _context = null!;
    private ReservaRepository _repository = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("reservas_test")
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

        _repository = new ReservaRepository(_context);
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

    [Test]
    public async Task GetReservaByCodigoReferenciaAsync_WhenReservaExists_ReturnsReserva()
    {
        // Arrange
        var cliente = CrearClienteValido();

        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "TEST01");

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservaByCodigoReferenciaAsync("TEST01");

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.CodigoRefencia, Is.EqualTo("TEST01"));
            Assert.That(result.ClienteId, Is.EqualTo(cliente.Id));
            Assert.That(result.Estado, Is.EqualTo(Estado.Confirmada));
            Assert.That(result.PrecioTotal, Is.EqualTo(105m));
        });
    }

    [Test]
    public async Task GetReservaByCodigoReferenciaAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        const string codigo = "NOEXISTE";

        // Act
        var result = await _repository.GetReservaByCodigoReferenciaAsync(codigo);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task CreateAsync_WhenReservaIsValid_SavesAndReturnsReserva()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "CREATE");

        // Act
        var result = await _repository.CreateAsync(reserva);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result.Id, Is.GreaterThan(0));
            Assert.That(result.CodigoRefencia, Is.EqualTo("CREATE"));
            Assert.That(result.ClienteId, Is.EqualTo(cliente.Id));
        });

        var saved = await _context.Reservas
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == result.Id);

        Assert.That(saved, Is.Not.Null);
    }

    [Test]
    public async Task GetByIdAsync_WhenReservaExists_ReturnsReserva()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "GET001");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Id, Is.EqualTo(reserva.Id));
    }

    [Test]
    public async Task GetByIdAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.GetByIdAsync(id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetByIdForMeAsync_WhenReservaBelongsToCliente_ReturnsReserva()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ME0001");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdForMeAsync(cliente.Id, reserva.Id);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(reserva.Id));
            Assert.That(result.ClienteId, Is.EqualTo(cliente.Id));
        });
    }

    [Test]
    public async Task GetByIdForMeAsync_WhenClienteDoesNotOwnReserva_ReturnsNull()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ME0002");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        const long otroClienteId = 999;

        // Act
        var result = await _repository.GetByIdForMeAsync(
            otroClienteId,
            reserva.Id);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetReservaByCodigoReferenciaForMeAsync_WhenClienteOwnsReserva_ReturnsReserva()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ME0003");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservaByCodigoReferenciaForMeAsync(
            cliente.Id,
            "ME0003");

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.CodigoRefencia, Is.EqualTo("ME0003"));
    }


    [Test]
    public async Task GetReservaByCodigoReferenciaForMeAsync_WhenClienteDoesNotOwnReserva_ReturnsNull()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ME0004");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservaByCodigoReferenciaForMeAsync(
            999,
            "ME0004");

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetAllAsync_WhenReservasExist_ReturnsAllReservas()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reservas = new List<Reserva>
        {
            CrearReservaValida(cliente.Id, "ALL001"),
            CrearReservaValida(cliente.Id, "ALL002"),
            CrearReservaValida(cliente.Id, "ALL003")
        };

        _context.Reservas.AddRange(reservas);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.That(result.Count(), Is.EqualTo(3));
    }
    [Test]
    public async Task GetPaginatedReservasAsync_WhenReservasExist_ReturnsCorrectPage()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        _context.Reservas.AddRange(
            CrearReservaValida(cliente.Id, "PAGE01"),
            CrearReservaValida(cliente.Id, "PAGE02"),
            CrearReservaValida(cliente.Id, "PAGE03"),
            CrearReservaValida(cliente.Id, "PAGE04"),
            CrearReservaValida(cliente.Id, "PAGE05")
        );

        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPaginatedReservasAsync(1, 2);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.items, Has.Count.EqualTo(2));
            Assert.That(result.count, Is.EqualTo(5));
            Assert.That(result.totalPages, Is.EqualTo(3));
            Assert.That(result.HasPreviousPage, Is.False);
            Assert.That(result.HasNextPage, Is.True);
        });
    }

    [Test]
    public async Task GetPaginatedReservasByCustomerIdAsync_FiltersByCustomer()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        _context.Reservas.AddRange(
            CrearReservaValida(cliente.Id, "CUST01"),
            CrearReservaValida(cliente.Id, "CUST02"),
            CrearReservaValida(cliente.Id, "CUST03")
        );

        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPaginatedReservasByCustomerIdAsync(
            cliente.Id, 1, 10);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.items, Has.Count.EqualTo(3));
            Assert.That(result.count, Is.EqualTo(3));
            Assert.That(result.totalPages, Is.EqualTo(1));
            Assert.That(result.HasPreviousPage, Is.False);
            Assert.That(result.HasNextPage, Is.False);
            Assert.That(result.items.All(r => r.ClienteId == cliente.Id), Is.True);
        });
    }

    [Test]
    public async Task ExistsAsync_WhenReservaExists_ReturnsTrue()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "EXIST1");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(reserva.Id);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task ExistsAsync_WhenReservaDoesNotExist_ReturnsFalse()
    {
        // Arrange
        const long id = 999;

        // Act
        var result = await _repository.ExistsAsync(id);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task UpdateNotaAsync_WhenReservaExists_UpdatesNota()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NOTA01");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var rowVersion = reserva.RowVersion;

        var request = new ReservaUpdateNotaRequestDto(
            "Nueva nota de prueba",
            rowVersion);

        // Act
        var result = await _repository.UpdateNotaAsync("NOTA01", request);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Notas, Is.EqualTo("Nueva nota de prueba"));

        var saved = await _context.Reservas
            .AsNoTracking()
            .FirstAsync(r => r.CodigoRefencia == "NOTA01");

        Assert.That(saved.Notas, Is.EqualTo("Nueva nota de prueba"));
    }

            [Test]
    public async Task UpdateNotaAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        var request = new ReservaUpdateNotaRequestDto(
            "Nueva nota",
            0);

        // Act
        var result = await _repository.UpdateNotaAsync("NOEXIST", request);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task UpdateStatusAsync_WhenReservaExists_UpdatesStatus()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "STAT01");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var request = new ReservaUpdateStatusRequestDto(
            Estado.EnCurso,
            reserva.RowVersion);

        // Act
        var result = await _repository.UpdateStatusAsync("STAT01", request);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Estado, Is.EqualTo(Estado.EnCurso));

        var saved = await _context.Reservas
            .AsNoTracking()
            .FirstAsync(r => r.CodigoRefencia == "STAT01");

        Assert.That(saved.Estado, Is.EqualTo(Estado.EnCurso));
    }

    [Test]
    public async Task UpdateStatusAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        var request = new ReservaUpdateStatusRequestDto(
            Estado.Cancelada,
            0);

        // Act
        var result = await _repository.UpdateStatusAsync("NOEXIST", request);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenReservaExists_UpdatesDates()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "DATE01");
        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var nuevaRecogida = new DateTime(
            2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

        var nuevaDevolucion = new DateTime(
            2026, 12, 18, 10, 0, 0, DateTimeKind.Utc);

        var request = new ReservaUpdateFechaRequestDto(
            nuevaRecogida,
            nuevaDevolucion,
            reserva.RowVersion);

        // Act
        var result = await _repository.UpdateFechasAsync("DATE01", request);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.FechaRecogida, Is.EqualTo(nuevaRecogida));
            Assert.That(result.FechaDevolucion, Is.EqualTo(nuevaDevolucion));
        });
    }

    [Test]
    public async Task UpdateFechasAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        var request = new ReservaUpdateFechaRequestDto(
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(3),
            0);

        // Act
        var result = await _repository.UpdateFechasAsync("NOEXIST", request);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetReservasNoPresentadasAsync_WhenConfirmedReservationIsPast_ReturnsReservation()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NOSHOW");

        reserva.FechaRecogida = DateTime.UtcNow.AddDays(-2);
        reserva.Estado = Estado.Confirmada;

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservasNoPresentadasAsync(DateTime.UtcNow);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].CodigoRefencia, Is.EqualTo("NOSHOW"));
        Assert.That(result[0].Cliente, Is.Not.Null);
        Assert.That(result[0].Cliente!.Usuario, Is.Not.Null);
    }
    [Test]
    public async Task GetReservasNoPresentadasAsync_WhenReservationIsNotConfirmed_ReturnsEmptyList()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NOSHOW");
        reserva.FechaRecogida = DateTime.UtcNow.AddDays(-2);
        reserva.Estado = Estado.Cancelada;

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservasNoPresentadasAsync(DateTime.UtcNow);

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetReservasConDevolucionTardiaAsync_WhenReservationIsOverdue_ReturnsReservation()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "LATE01");

        reserva.Estado = Estado.EnCurso;
        reserva.FechaDevolucion = DateTime.UtcNow.AddDays(-1);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservasConDevolucionTardiaAsync(
            DateTime.UtcNow);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].CodigoRefencia, Is.EqualTo("LATE01"));
        Assert.That(result[0].Cliente, Is.Not.Null);
        Assert.That(result[0].Cliente!.Usuario, Is.Not.Null);
    }

    [Test]
    public async Task GetReservasConDevolucionTardiaAsync_WhenReservationIsNotOverdue_ReturnsEmptyList()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "LATE02");

        reserva.Estado = Estado.EnCurso;
        reserva.FechaDevolucion = DateTime.UtcNow.AddDays(2);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservasConDevolucionTardiaAsync(
            DateTime.UtcNow);

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetReservasPendientesDePagoAsync_WhenPendingReservationsExist_ReturnsThem()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);
        await _context.SaveChangesAsync();

        var pendiente = CrearReservaValida(cliente.Id, "PAY001");
        pendiente.Estado = Estado.Pendiente;

        var confirmada = CrearReservaValida(cliente.Id, "PAY002");
        confirmada.Estado = Estado.Confirmada;

        _context.Reservas.AddRange(pendiente, confirmada);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetReservasPendientesDePagoAsync();

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].CodigoRefencia, Is.EqualTo("PAY001"));
        Assert.That(result[0].Estado, Is.EqualTo(Estado.Pendiente));
        Assert.That(result[0].Cliente, Is.Not.Null);
        Assert.That(result[0].Cliente!.Usuario, Is.Not.Null);
    }
    private static Reserva CrearReservaValida(long clienteId, string codigoReferencia)
    {
        return new Reserva
        {
            CodigoRefencia = codigoReferencia,
            ClienteId = clienteId,
            Categoria = CategoriaEnum.Descapotable,

            FechaCreacion = DateTime.UtcNow,

            FechaRecogida = new DateTime(
                2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),

            FechaDevolucion = new DateTime(
                2026, 12, 12, 10, 0, 0, DateTimeKind.Utc),

            Estado = Estado.Confirmada,
            PrecioTotal = 105m,
            Notas = "Reserva creada para pruebas de integración"
        };
    }

    private static Cliente CrearClienteValido()
    {
        var usuario = new Usuario
        {
            UserName = "cliente.test@reservas.local",
            NormalizedUserName = "CLIENTE.TEST@RESERVAS.LOCAL",
            Email = "cliente.test@reservas.local",
            NormalizedEmail = "CLIENTE.TEST@RESERVAS.LOCAL",
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        return new Cliente
        {
            Usuario = usuario,
            Nombre = "Cliente",
            Apellidos = "De Prueba",
            FechaNacimiento = new DateTime(1995, 5, 15, 0, 0, 0, DateTimeKind.Utc),
            Dni = "12345678Z",
            Nie = null,
            Pasaporte = null,
            NumeroPermisoConducir = "X1234567",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsActivo = true,
            DeletedAt = null
        };
    }

    private static Usuario CrearUsuarioValido(string email)
    {
        return new Usuario
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static Trabajador CrearTrabajadorValido(Usuario usuario)
    {
        return new Trabajador
        {
            Usuario = usuario,
            Nombre = "Trabajador",
            Apellidos = "De Prueba",
            Dni = "87654321X",
            FechaIngreso = DateTime.UtcNow,
            TipoTrabajador = TipoTrabajador.Operaciones,
            IsActivo = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static Marca CrearMarcaValida()
    {
        return new Marca
        {
            Nombre = "Toyota",
            Wb = "https://www.toyota.es",
            Pais = "Japón",
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };
    }
    private static Album CrearAlbumValido()
    {
        var ahora = DateTime.UtcNow;

        return new Album
        {
            Imagenes = new List<Imagen>(),
            Active = true,
            CreatedAt = ahora,
            UpdatedAt = ahora,
            DeletedAt = null
        };
    }

    private static Vehiculo CrearVehiculoValido(long marcaId)
    {
        return new Vehiculo
        {
            Matricula = "1234ABC",
            MarcaId = marcaId,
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
            Album = CrearAlbumValido(),
            Estado = EstadoEnum.Disponible,
            UltimaRevision = DateTime.UtcNow,
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    [Test]
    public async Task UpdateVehicleAsync_WhenReservaExists_UpdatesVehicle()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        var reserva = CrearReservaValida(cliente.Id, "VEH001");
        _context.Reservas.Add(reserva);

        await _context.SaveChangesAsync();

        var request = new ReservaUpdateVehicleRequestDto(
            vehiculo.Id!,
            reserva.RowVersion);

        // Act
        var result = await _repository.UpdateVehicleAsync("VEH001", request);

        // Assert
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.VehiculoId, Is.EqualTo(vehiculo.Id));

        var saved = await _context.Reservas
            .AsNoTracking()
            .FirstAsync(r => r.CodigoRefencia == "VEH001");

        Assert.That(saved.VehiculoId, Is.EqualTo(vehiculo.Id));
    }

    [Test]
    public async Task UpdateVehicleAsync_WhenReservaDoesNotExist_ReturnsNull()
    {
        // Arrange
        var request = new ReservaUpdateVehicleRequestDto("vehiculo01", 0);

        // Act
        var result = await _repository.UpdateVehicleAsync("NOEXIST", request);

        // Assert
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task ExistsReservaSolapadaAsync_WhenDatesOverlap_ReturnsTrue()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "SOL001");
        reserva.VehiculoId = vehiculo.Id;
        reserva.FechaRecogida = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        reserva.FechaDevolucion = new DateTime(2027, 1, 12, 10, 0, 0, DateTimeKind.Utc);
        reserva.Estado = Estado.Confirmada;

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaRecogida = new DateTime(2027, 1, 11, 10, 0, 0, DateTimeKind.Utc);
        var fechaDevolucion = new DateTime(2027, 1, 13, 10, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.ExistsReservaSolapadaAsync(
            vehiculo.Id!,
            fechaRecogida,
            fechaDevolucion);

        // Assert
        Assert.That(result, Is.True);
    }
    [Test]
    public async Task ExistsReservaSolapadaAsync_WhenDatesDoNotOverlap_ReturnsFalse()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "SOL002");
        reserva.VehiculoId = vehiculo.Id;
        reserva.FechaRecogida = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        reserva.FechaDevolucion = new DateTime(2027, 1, 12, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaRecogida = new DateTime(2027, 1, 12, 10, 0, 0, DateTimeKind.Utc);
        var fechaDevolucion = new DateTime(2027, 1, 14, 10, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.ExistsReservaSolapadaAsync(
            vehiculo.Id!,
            fechaRecogida,
            fechaDevolucion);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ExistsReservaSolapadaAsync_WhenReservationIsCancelled_ReturnsFalse()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "SOL003");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Cancelada;
        reserva.FechaRecogida = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        reserva.FechaDevolucion = new DateTime(2027, 1, 12, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaRecogida = new DateTime(2027, 1, 11, 10, 0, 0, DateTimeKind.Utc);
        var fechaDevolucion = new DateTime(2027, 1, 13, 10, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.ExistsReservaSolapadaAsync(
            vehiculo.Id!,
            fechaRecogida,
            fechaDevolucion);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ExistsReservaSolapadaAsync_WhenReservationIsExcluded_ReturnsFalse()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "SOL004");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Confirmada;
        reserva.FechaRecogida = new DateTime(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        reserva.FechaDevolucion = new DateTime(2027, 1, 12, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaRecogida = new DateTime(2027, 1, 11, 10, 0, 0, DateTimeKind.Utc);
        var fechaDevolucion = new DateTime(2027, 1, 13, 10, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.ExistsReservaSolapadaAsync(
            vehiculo.Id!,
            fechaRecogida,
            fechaDevolucion,
            reserva.Id);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ExistsReservasActivasAsync_WhenAnotherActiveReservationExists_ReturnsTrue()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reservaExcluir = CrearReservaValida(cliente.Id, "ACT001");
        reservaExcluir.VehiculoId = vehiculo.Id;

        var otraReserva = CrearReservaValida(cliente.Id, "ACT002");
        otraReserva.VehiculoId = vehiculo.Id;
        otraReserva.Estado = Estado.Confirmada;
        otraReserva.FechaRecogida = new DateTime(2027, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        otraReserva.FechaDevolucion = new DateTime(2027, 1, 17, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.AddRange(reservaExcluir, otraReserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsReservasActivasAsync(
            vehiculo.Id!,
            reservaExcluir.Id);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task ExistsReservasActivasAsync_WhenOnlyExcludedReservationExists_ReturnsFalse()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "ACT003");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Confirmada;

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsReservasActivasAsync(
            vehiculo.Id!,
            reserva.Id);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ExistsReservasActivasAsync_WhenOtherReservationIsCancelled_ReturnsFalse()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        _context.Vehiculos.Add(vehiculo);

        await _context.SaveChangesAsync();

        var reservaExcluir = CrearReservaValida(cliente.Id, "ACT004");
        reservaExcluir.VehiculoId = vehiculo.Id;

        var reservaCancelada = CrearReservaValida(cliente.Id, "ACT005");
        reservaCancelada.VehiculoId = vehiculo.Id;
        reservaCancelada.Estado = Estado.Cancelada;

        _context.Reservas.AddRange(reservaExcluir, reservaCancelada);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsReservasActivasAsync(
            vehiculo.Id!,
            reservaExcluir.Id);

        // Assert
        Assert.That(result, Is.False);
    }   

    [Test]
    public async Task GetReservasConVehiculoNoDisponibleAsync_WhenConfirmedReservationHasVehicleInRental_ReturnsReservation()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        vehiculo.Estado = EstadoEnum.EnAlquiler;

        _context.Vehiculos.Add(vehiculo);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NODISP");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Confirmada;
        reserva.FechaRecogida = new DateTime(2027, 2, 10, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaInicio = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var fechaFin = new DateTime(2027, 2, 20, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.GetReservasConVehiculoNoDisponibleAsync(
            fechaInicio,
            fechaFin);

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result.First().CodigoRefencia, Is.EqualTo("NODISP"));
        Assert.That(result.First().Vehiculo, Is.Not.Null);
        Assert.That(result.First().Vehiculo!.Estado, Is.EqualTo(EstadoEnum.EnAlquiler));
    }

    [Test]
    public async Task GetReservasConVehiculoNoDisponibleAsync_WhenVehicleIsAvailable_ReturnsEmptyList()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        vehiculo.Estado = EstadoEnum.Disponible;

        _context.Vehiculos.Add(vehiculo);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NOD002");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Confirmada;
        reserva.FechaRecogida = new DateTime(2027, 2, 10, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaInicio = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var fechaFin = new DateTime(2027, 2, 20, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.GetReservasConVehiculoNoDisponibleAsync(
            fechaInicio,
            fechaFin);

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetReservasConVehiculoNoDisponibleAsync_WhenPickupDateIsOutsideRange_ReturnsEmptyList()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        vehiculo.Estado = EstadoEnum.EnAlquiler;

        _context.Vehiculos.Add(vehiculo);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NOD003");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Confirmada;
        reserva.FechaRecogida = new DateTime(2027, 3, 10, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaInicio = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var fechaFin = new DateTime(2027, 2, 20, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.GetReservasConVehiculoNoDisponibleAsync(
            fechaInicio,
            fechaFin);

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task GetReservasConVehiculoNoDisponibleAsync_WhenReservationIsNotConfirmed_ReturnsEmptyList()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var marca = CrearMarcaValida();
        _context.Marcas.Add(marca);

        await _context.SaveChangesAsync();

        var vehiculo = CrearVehiculoValido(marca.Id);
        vehiculo.Estado = EstadoEnum.EnAlquiler;

        _context.Vehiculos.Add(vehiculo);
        await _context.SaveChangesAsync();

        var reserva = CrearReservaValida(cliente.Id, "NOD004");
        reserva.VehiculoId = vehiculo.Id;
        reserva.Estado = Estado.Pendiente;
        reserva.FechaRecogida = new DateTime(2027, 2, 10, 10, 0, 0, DateTimeKind.Utc);

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        var fechaInicio = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        var fechaFin = new DateTime(2027, 2, 20, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var result = await _repository.GetReservasConVehiculoNoDisponibleAsync(
            fechaInicio,
            fechaFin);

        // Assert
        Assert.That(result, Is.Empty);
    }

    // [Test]
    // public async Task GetPaginatedReservasByEmployeeIdAsync_WhenReservationsExist_FiltersByEmployee()
    // {
    //     // Arrange
    //     var cliente = CrearClienteValido();
    //     _context.Clientes.Add(cliente);

    //     var trabajador1 = CrearTrabajadorValido(
    //         CrearUsuarioValido("trabajador1@test.local"));

    //     var trabajador2 = CrearTrabajadorValido(
    //         CrearUsuarioValido("trabajador2@test.local"));

    //     _context.Trabajadores.AddRange(trabajador1, trabajador2);

    //     await _context.SaveChangesAsync();

    //     var reserva1 = CrearReservaValida(cliente.Id, "EMP001");
    //     reserva1.TrabajadorId = trabajador1.Id;

    //     var reserva2 = CrearReservaValida(cliente.Id, "EMP002");
    //     reserva2.TrabajadorId = trabajador1.Id;

    //     var reserva3 = CrearReservaValida(cliente.Id, "EMP003");
    //     reserva3.TrabajadorId = trabajador2.Id;

    //     _context.Reservas.AddRange(reserva1, reserva2, reserva3);
    //     await _context.SaveChangesAsync();

    //     // Act
    //     var result = await _repository.GetPaginatedReservasByEmployeeIdAsync(
    //         trabajador1.Id,
    //         1,
    //         10);

    //     // Assert
    //     Assert.Multiple(() =>
    //     {
    //         Assert.That(result.items, Has.Count.EqualTo(2));
    //         Assert.That(result.count, Is.EqualTo(2));
    //         Assert.That(result.totalPages, Is.EqualTo(1));
    //         Assert.That(result.HasPreviousPage, Is.False);
    //         Assert.That(result.HasNextPage, Is.False);

    //         Assert.That(
    //             result.items.All(r => r.TrabajadorId == trabajador1.Id),
    //             Is.True);
    //     });
    // }

    [Test]
    public async Task GetPaginatedReservasByEmployeeIdAsync_WhenSecondPageIsRequested_ReturnsCorrectPage()
    {
        // Arrange
        var cliente = CrearClienteValido();
        _context.Clientes.Add(cliente);

        var trabajador = CrearTrabajadorValido(
            CrearUsuarioValido("trabajador3@test.local"));

        _context.Trabajadores.Add(trabajador);

        await _context.SaveChangesAsync();

        var reserva1 = CrearReservaValida(cliente.Id, "PAG001");
        reserva1.TrabajadorId = trabajador.Id;
        reserva1.FechaCreacion = DateTime.UtcNow.AddDays(-3);

        var reserva2 = CrearReservaValida(cliente.Id, "PAG002");
        reserva2.TrabajadorId = trabajador.Id;
        reserva2.FechaCreacion = DateTime.UtcNow.AddDays(-2);

        var reserva3 = CrearReservaValida(cliente.Id, "PAG003");
        reserva3.TrabajadorId = trabajador.Id;
        reserva3.FechaCreacion = DateTime.UtcNow.AddDays(-1);

        _context.Reservas.AddRange(reserva1, reserva2, reserva3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetPaginatedReservasByEmployeeIdAsync(
            trabajador.Id,
            2,
            2);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.items, Has.Count.EqualTo(1));
            Assert.That(result.count, Is.EqualTo(3));
            Assert.That(result.totalPages, Is.EqualTo(2));
            Assert.That(result.HasPreviousPage, Is.True);
            Assert.That(result.HasNextPage, Is.False);

            Assert.That(
                result.items[0].CodigoRefencia,
                Is.EqualTo("PAG001"));
        });
    }
    [Test]
    public async Task GetOficinaById_WhenOfficeExists_ReturnsOffice()
    {
        // Arrange
        var trabajador = CrearTrabajadorValido(
            CrearUsuarioValido("responsable@test.local"));

        _context.Trabajadores.Add(trabajador);
        await _context.SaveChangesAsync();

        var oficina = new Oficina
        {
            Name = "Oficina Central",
            Telefono = "912345678",
            Horario = "Lunes a Viernes",
            IdResponsable = trabajador.Id,
            Responsable = trabajador,
            Direccion = new Direccion
            {
                Calle = "Calle Mayor 10",
                CodigoPostal = "28013",
                Ciudad = "Madrid"
            },
            Localizacion = new Localizacion
            {
                Latitud = 40.416775m,
                Longitud = -3.703790m
            },
            CreatedAt = DateTime.UtcNow,
            Activo = true
        };

        _context.Oficinas.Add(oficina);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetOficinaById(oficina.Id);

        // Assert
        Assert.That(result, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(result!.Id, Is.EqualTo(oficina.Id));
            Assert.That(result.Name, Is.EqualTo("Oficina Central"));
            Assert.That(result.Telefono, Is.EqualTo("912345678"));
            Assert.That(result.Direccion.Ciudad, Is.EqualTo("Madrid"));
            Assert.That(result.Responsable.Id, Is.EqualTo(trabajador.Id));
        });
    }

    [Test]
    public async Task GetOficinaById_WhenOfficeDoesNotExist_ReturnsNull()
    {
        // Arrange
        const long oficinaId = 9999;

        // Act
        var result = await _repository.GetOficinaById(oficinaId);

        // Assert
        Assert.That(result, Is.Null);
    }
}