using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using APIAlquilerVehiculos.Services.Reservas;
using APIAlquilerVehiculos.Services.Email;
using APIAlquilerVehiculos.Services.Cassandra;
using APIAlquilerVehiculos.Repositories.Clientes;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Usuarios;
using APIAlquilerVehiculos.Services.Pagos;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Dtos.Usuarios;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Errors.Usuarios;
using CSharpFunctionalExtensions;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Repositories.Clientes;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Cassandra;
using APIAlquilerVehiculos.Services.Email;
using APIAlquilerVehiculos.Services.Pagos;
using APIAlquilerVehiculos.Services.Reservas;
using APIAlquilerVehiculos.Services.Usuarios;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Moq;
using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Entities.Cassandra;
using APIAlquilerVehiculos.storage;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;
[TestFixture]
public class ReservaServiceTests
{
    private Mock<IReservaRepository> _repository = null!;
    private Mock<ILogger<ReservaService>> _logger = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<ILineaReservaService> _lineaService = null!;
    private Mock<ILineaReservaFactory> _lineaReservaFactory = null!;
    private Mock<IDisponibilidadService> _disponibilidadService = null!;
    private Mock<IVehiculosRepository> _vehiculoRepository = null!;
    private Mock<IClienteRepository> _clienteRepository = null!;
    private Mock<IRecargoRepository> _recargoRepository = null!;
    private Mock<INotificationService> _notificationService = null!;
    private Mock<IReservaEventoService> _reservaEventoService = null!;
    private Mock<INotificationEmailService> _notificationEmailService = null!;
    private Mock<IUsuarioService> _usuarioService = null!;
    private Mock<IPagoService> _pagoService = null!;
    private IncidenciaService _incidenciaService = null!;
    private Mock<IFacturaService> _facturaService = null!;


    private ReservaService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<IReservaRepository>();
        _logger = new Mock<ILogger<ReservaService>>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _lineaService = new Mock<ILineaReservaService>();
        _lineaReservaFactory = new Mock<ILineaReservaFactory>();
        _disponibilidadService = new Mock<IDisponibilidadService>();
        _vehiculoRepository = new Mock<IVehiculosRepository>();
        _clienteRepository = new Mock<IClienteRepository>();
        _recargoRepository = new Mock<IRecargoRepository>();
        _notificationService = new Mock<INotificationService>();
        _reservaEventoService = new Mock<IReservaEventoService>();
        _notificationEmailService = new Mock<INotificationEmailService>();
        _usuarioService = new Mock<IUsuarioService>();
        _pagoService = new Mock<IPagoService>();
        _incidenciaService = new IncidenciaService();
        _facturaService = new Mock<IFacturaService>();
        

        _service = new ReservaService(
            _repository.Object,
            _logger.Object,
            _unitOfWork.Object,
            _lineaService.Object,
            _lineaReservaFactory.Object,
            _disponibilidadService.Object,
            _vehiculoRepository.Object,
            _clienteRepository.Object,
            _incidenciaService,
            _recargoRepository.Object,
            _notificationService.Object,
            _reservaEventoService.Object,
            _notificationEmailService.Object,
            _usuarioService.Object,
            _pagoService.Object,
            _facturaService.Object
        );

    }


    private static Reserva CrearReserva()
    {
        return new Reserva
        {
            Id = 10,
            CodigoRefencia = "RES-TEST-001",
            ClienteId = 20,
            TrabajadorId = 30,
            VehiculoId = "VEH-001",
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(2026, 12, 10),
            FechaDevolucion = new DateTime(2026, 12, 15),
            Estado = Estado.Pendiente,
            PrecioTotal = 250m,
            RowVersion = 1
        };
    }
    private static (
        List<Reserva> items, int count, int totalPages, bool HasPreviousPage, bool HasNextPage
    ) CrearRespuestaPaginada()
    {
        return (
            new List<Reserva>
            {
                CrearReserva(10),
                CrearReserva(11)
            },
            2,
            1,
            false,
            false
        );
    }
    private static Reserva CrearReserva(long id = 10)
    {
        return new Reserva
        {
            Id = id,
            CodigoRefencia = $"RES-TEST-{id}",
            ClienteId = 20,
            TrabajadorId = 30,
            VehiculoId = "VEH-001",
            FechaCreacion = DateTime.UtcNow,
            FechaRecogida = new DateTime(2026, 12, 10),
            FechaDevolucion = new DateTime(2026, 12, 15),
            Estado = Estado.Pendiente,
            PrecioTotal = 250m,
            RowVersion = 1
        };
    }
    private static Cliente CrearCliente()
    {
        return new Cliente
        {
            Id = 50,
            IdUsuario = 20,
            Nombre = "Juan",
            Usuario= new(),
            Apellidos = "Pérez",
            FechaNacimiento = new DateTime(1995, 5, 10),
            IsActivo = true,
            CreatedAt = DateTime.UtcNow
        };
    }
    [Test]
    public async Task GetReservaByIdAsync_WhenReservaExists_ReturnsSuccess()
    {
        // Arrange
        const long reservaId = 10;
        var reserva = CrearReserva();

        _repository
            .Setup(r => r.GetByIdAsync(reservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.GetReservaByIdAsync(reservaId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(reservaId));
            Assert.That(result.Value.CodigoRefencia, Is.EqualTo("RES-TEST-001"));
            Assert.That(result.Value.PrecioTotal, Is.EqualTo(250m));
            Assert.That(result.Value.Estado, Is.EqualTo(Estado.Pendiente));
            Assert.That(result.Value.RowVersion, Is.EqualTo(1));
        });

        _repository.Verify(
            r => r.GetByIdAsync(reservaId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetReservaByIdAsync_WhenReservaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long reservaId = 10;

        _repository
            .Setup(r => r.GetByIdAsync(reservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.GetReservaByIdAsync(reservaId);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetByIdAsync(reservaId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetReservaByCodigoReferenciaAsync_WhenReservaExists_ReturnsSuccess()
    {
        // Arrange
        const string codigo = "RES-TEST-001";
        var reserva = CrearReserva();

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.GetReservaByCodigoReferenciaAsync(codigo);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.CodigoRefencia, Is.EqualTo(codigo));
            Assert.That(result.Value.Id, Is.EqualTo(10));
        });

        _repository.Verify(
            r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetReservaByCodigoReferenciaAsync_WhenReservaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const string codigo = "RES-INEXISTENTE";

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.GetReservaByCodigoReferenciaAsync(codigo);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetReservaByIdForMeAsync_WhenClienteDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long clienteId = 20;
        const long reservaId = 10;

        _clienteRepository
            .Setup(r => r.FindByUserId(clienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.GetReservaByIdForMeAsync(clienteId, reservaId);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetByIdForMeAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetReservaByIdForMeAsync_WhenReservaExists_ReturnsSuccess()
    {
        // Arrange
        const long usuarioId = 20;
        const long clienteId = 50;
        const long reservaId = 10;

        var cliente = CrearCliente();
        var reserva = CrearReserva();

        _clienteRepository
            .Setup(r => r.FindByUserId(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _repository
            .Setup(r => r.GetByIdForMeAsync(clienteId, reservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.GetReservaByIdForMeAsync(usuarioId, reservaId);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(reservaId));
        });

        _repository.Verify(
            r => r.GetByIdForMeAsync(clienteId, reservaId, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetReservaByIdForMeAsync_WhenReservaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long usuarioId = 20;
        const long clienteId = 50;
        const long reservaId = 10;

        _clienteRepository
            .Setup(r => r.FindByUserId(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _repository
            .Setup(r => r.GetByIdForMeAsync(clienteId, reservaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.GetReservaByIdForMeAsync(usuarioId, reservaId);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetByIdForMeAsync(clienteId, reservaId, It.IsAny<CancellationToken>()),
            Times.Once);
    }


    [Test]
    public async Task GetReservaByCodigoReferenciaForMeAsync_WhenClienteDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long usuarioId = 20;
        const string codigo = "RES-001";

        _clienteRepository
            .Setup(r => r.FindByUserId(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.GetReservaByCodigoReferenciaForMeAsync(usuarioId, codigo);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetReservaByCodigoReferenciaForMeAsync(
                It.IsAny<long>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetReservaByCodigoReferenciaForMeAsync_WhenReservaExists_ReturnsSuccess()
    {
        // Arrange
        const long usuarioId = 20;
        const long clienteId = 50;
        const string codigo = "RES-TEST-001";

        var reserva = CrearReserva();

        _clienteRepository
            .Setup(r => r.FindByUserId(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaForMeAsync(
                clienteId,
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.GetReservaByCodigoReferenciaForMeAsync(usuarioId, codigo);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.CodigoRefencia, Is.EqualTo(codigo));
        });

        _repository.Verify(
            r => r.GetReservaByCodigoReferenciaForMeAsync(
                clienteId,
                codigo,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetReservaByCodigoReferenciaForMeAsync_WhenReservaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long usuarioId = 20;
        const long clienteId = 50;
        const string codigo = "RES-INEXISTENTE";

        _clienteRepository
            .Setup(r => r.FindByUserId(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaForMeAsync(
                clienteId,
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.GetReservaByCodigoReferenciaForMeAsync(usuarioId, codigo);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetReservaByCodigoReferenciaForMeAsync(
                clienteId,
                codigo,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllReservasAsync_WhenReservationsExist_ReturnsSuccess()
    {
        // Arrange
        var reservas = new List<Reserva>
        {
            CrearReserva(10),
            CrearReserva(11)
        };

        _repository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservas);

        // Act
        var result = await _service.GetAllReservasAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Has.Count.EqualTo(2));
            Assert.That(result.Value[0].Id, Is.EqualTo(10));
        });

        _repository.Verify(
            r => r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetAllReservasAsync_WhenNoReservationsExist_ReturnsEmptyList()
    {
        // Arrange
        _repository
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva>());

        // Act
        var result = await _service.GetAllReservasAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.Empty);
        });

        _repository.Verify(
            r => r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetPaginatedReservasAsync_WhenReservationsExist_ReturnsPaginatedSuccess()
    {
        // Arrange
        const int pageNumber = 1;
        const int pageSize = 10;

        _repository
            .Setup(r => r.GetPaginatedReservasAsync(
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaPaginada());

        // Act
        var result = await _service.GetPaginatedReservasAsync(pageNumber, pageSize);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Count, Is.EqualTo(2));
            Assert.That(result.Value.TotalPages, Is.EqualTo(1));
            Assert.That(result.Value.HasPreviusPage, Is.False);
            Assert.That(result.Value.HasNextPage, Is.False);
        });

        _repository.Verify(
            r => r.GetPaginatedReservasAsync(
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetPaginatedReservasByCustomerIdAsync_WhenReservationsExist_ReturnsPaginatedSuccess()
    {
        // Arrange
        const long clienteId = 50;
        const int pageNumber = 1;
        const int pageSize = 10;

        _repository
            .Setup(r => r.GetPaginatedReservasByCustomerIdAsync(
                clienteId,
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaPaginada());

        // Act
        var result = await _service.GetPaginatedReservasByCustomerIdAsync(
            clienteId,
            pageNumber,
            pageSize);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Count, Is.EqualTo(2));
            Assert.That(result.Value.TotalPages, Is.EqualTo(1));
        });

        _repository.Verify(
            r => r.GetPaginatedReservasByCustomerIdAsync(
                clienteId,
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetPaginatedReservasByUserIdAsync_WhenClienteDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const long usuarioId = 20;

        _clienteRepository
            .Setup(r => r.FindByUserId(
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.GetPaginatedReservasByUserIdAsync(
            usuarioId,
            1,
            10);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetPaginatedReservasByCustomerIdAsync(
                It.IsAny<long>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task GetPaginatedReservasByUserIdAsync_WhenClienteExists_UsesClienteId()
    {
        // Arrange
        const long usuarioId = 20;
        const long clienteId = 50;
        const int pageNumber = 1;
        const int pageSize = 10;

        _clienteRepository
            .Setup(r => r.FindByUserId(
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _repository
            .Setup(r => r.GetPaginatedReservasByCustomerIdAsync(
                clienteId,
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaPaginada());

        // Act
        var result = await _service.GetPaginatedReservasByUserIdAsync(
            usuarioId,
            pageNumber,
            pageSize);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Count, Is.EqualTo(2));
        });

        _repository.Verify(
            r => r.GetPaginatedReservasByCustomerIdAsync(
                clienteId,
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task GetPaginatedReservasByEmployeeIdAsync_WhenReservationsExist_ReturnsPaginatedSuccess()
    {
        // Arrange
        const long trabajadorId = 30;
        const int pageNumber = 1;
        const int pageSize = 10;

        _repository
            .Setup(r => r.GetPaginatedReservasByEmployeeIdAsync(
                trabajadorId,
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaPaginada());

        // Act
        var result = await _service.GetPaginatedReservasByEmployeeIdAsync(
            trabajadorId,
            pageNumber,
            pageSize);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Count, Is.EqualTo(2));
            Assert.That(result.Value.TotalPages, Is.EqualTo(1));
        });

        _repository.Verify(
            r => r.GetPaginatedReservasByEmployeeIdAsync(
                trabajadorId,
                pageNumber,
                pageSize,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateNotaAsync_WhenReservaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const string codigo = "RES-INEXISTENTE";

        var request = new ReservaUpdateNotaRequestDto(
            "Nueva nota",
            1);

        _repository
            .Setup(r => r.UpdateNotaAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateNotaAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.UpdateNotaAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
    [Test]
    public async Task UpdateNotaAsync_WhenReservaExists_ReturnsUpdatedReserva()
    {
        // Arrange
        const string codigo = "RES-TEST-001";
        const string nuevaNota = "Nueva nota de prueba";

        var request = new ReservaUpdateNotaRequestDto(
            nuevaNota,
            1);

        var reserva = CrearReserva();
        reserva.Notas = nuevaNota;

        _repository
            .Setup(r => r.UpdateNotaAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.UpdateNotaAsync(codigo, request);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.Id, Is.EqualTo(reserva.Id));
            Assert.That(result.Value.Notas, Is.EqualTo(nuevaNota));
            Assert.That(result.Value.CodigoRefencia, Is.EqualTo(codigo));
        });

        _repository.Verify(
            r => r.UpdateNotaAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
    [Test]
    public void UpdateNotaAsync_WhenRepositoryThrows_PropagatesException()
    {
        // Arrange
        const string codigo = "RES-TEST-001";

        var request = new ReservaUpdateNotaRequestDto(
            "Nueva nota",
            1);

        _repository
            .Setup(r => r.UpdateNotaAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de base de datos"));

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.UpdateNotaAsync(codigo, request));

        _repository.Verify(
            r => r.UpdateNotaAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenReservationDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const string codigo = "RES-001";

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _clienteRepository.Verify(
            r => r.FindByIdAsync(
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenClientDoesNotExist_ReturnsFailure()
    {
        // Arrange
        const string codigo = "RES-001";

        var reserva = CrearReserva();

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _usuarioService.Verify(
            u => u.GetByIdAsync(
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenUserDoesNotExist_ReturnsFailure()
    {
        // Arrange
        var reserva = CrearReserva();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<UsuarioDetalleDto, DomainError>(
                UsuarioErrors.NotFound(20)));

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _repository.Verify(
            r => r.GetOficinaById(It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenOfficeDoesNotExist_ReturnsFailure()
    {
        // Arrange
        var reserva = CrearReserva();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<UsuarioDetalleDto, DomainError>(
                CrearUsuarioDetalle()));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Oficina?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }
    [Test]
    public async Task UpdateFechasAsync_WhenOfficeScheduleIsInvalid_ReturnsFailure()
    {
        // Arrange
        var reserva = CrearReserva();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 12, 10, 0, 0), // Sábado
            new DateTime(2026, 12, 14, 10, 0, 0), // Lunes
            1
        );

        var oficina = new Oficina
        {
            Horario = "09:00-18:00"
        };

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente());

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<UsuarioDetalleDto, DomainError>(
                CrearUsuarioDetalle()));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oficina);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _disponibilidadService.Verify(
            s => s.EstaDisponibleAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenVehicleIsNotAvailable_ReturnsFailureAndRollsBack()
    {
        // Arrange
        var reserva = CrearReserva();
        var codigo = reserva.CodigoRefencia!;

        var cliente = CrearCliente();

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        var oficina = new Oficina
        {
            Horario = "09:00-18:00"
        };

        var error = DisponibilidadErrors.VehiculoNoDisponible(
            reserva.VehiculoId!);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        // Aquí configura el resultado exitoso de GetByIdAsync
        // según el tipo de DTO que devuelva tu IUsuarioService.

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oficina);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                reserva.VehiculoId!,
                request.FechaRecogida,
                request.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<Vehiculo, DomainError>(error));

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _repository.Verify(
            r => r.UpdateFechasAsync(
                It.IsAny<string>(),
                It.IsAny<ReservaUpdateFechaRequestDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Vehiculo CrearVehiculo()
    {
        return new Vehiculo
        {
            Id = "VEHICULO001",
            Matricula = "1234ABC",
            MarcaId = 1,
            Modelo = "Modelo Test",
            Acriss = "MDMR",
            categoria = CategoriaEnum.Coupe,
            Concesionario_id = 1,
            precioPorDia = 50m,
            Color = "Blanco",
            Combustible = CombustibleEnum.Gasolina,
            Maletero = 400,
            NumeroPlazas = 5,
            Autonomia = 600,
            AlbumId = 1,
            Estado = EstadoEnum.Disponible,
            UltimaRevision = DateTime.UtcNow,
            Activo = true,
            CreatedAt = DateTime.UtcNow,
            Marca = new Marca(),
            Album = new Album()
        };
    }

    [Test]
    public async Task UpdateFechasAsync_WhenRepositoryReturnsNull_RollsBackTransaction()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var vehiculo = CrearVehiculo();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        var oficina = new Oficina
        {
            Horario = "09:00-18:00"
        };

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        // Configurar aquí GetByIdAsync del usuario con tu tipo real.

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oficina);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                reserva.VehiculoId!,
                request.FechaRecogida,
                request.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<Vehiculo, DomainError>(vehiculo));

        _repository
            .Setup(r => r.UpdateFechasAsync(
                codigo, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.CommitTransactionAsync(),
            Times.Never);

        _unitOfWork.Verify(
            u => u.SaveChangesAsync(),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenUserDoesNotExist_ReturnsFailuree()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        var error = UsuarioErrors.NotFound(cliente.IdUsuario);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure<UsuarioDetalleDto, DomainError>(error));

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(error));
        });

        _repository.Verify(
            r => r.GetOficinaById(
                It.IsAny<long>(), It.IsAny<CancellationToken>()),
            Times.Never);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _disponibilidadService.Verify(
            s => s.EstaDisponibleAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenOfficeDoesNotExist_ReturnsFailuree()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        // El usuario devuelve éxito. No necesitamos sus datos,
        // porque el método terminará antes de utilizarlos.
        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(null!));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Oficina?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(
                NotFoundError.FromResource("Oficina", "1")));
        });

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _disponibilidadService.Verify(
            s => s.EstaDisponibleAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenOfficeDoesNotExist_ReturnsFailureee()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        var error = NotFoundError.FromResource("Oficina", "1");

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(null!));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Oficina?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(error));
        });

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _disponibilidadService.Verify(
            s => s.EstaDisponibleAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenPickupDateIsOutsideOfficeSchedule_ReturnsFailure()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 12, 10, 0, 0), // Sábado
            new DateTime(2026, 12, 14, 10, 0, 0), // Lunes
            1
        );

        var oficina = new Oficina
        {
            Horario = "09:00-18:00"
        };

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(null!));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oficina);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _disponibilidadService.Verify(
            s => s.EstaDisponibleAsync(
                It.IsAny<string>(),
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<long?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsyncs_WhenVehicleIsNotAvailable_ReturnsFailureAndRollsBack()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        var oficina = new Oficina
        {
            Horario = "09:00-18:00"
        };

        var error = DisponibilidadErrors.VehiculoNoDisponible(
            reserva.VehiculoId!);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(null!));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oficina);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                reserva.VehiculoId!,
                request.FechaRecogida,
                request.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure<Vehiculo, DomainError>(error));

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error, Is.EqualTo(error));
        });

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.CommitTransactionAsync(),
            Times.Never);

        _repository.Verify(
            r => r.UpdateFechasAsync(
                It.IsAny<string>(),
                It.IsAny<ReservaUpdateFechaRequestDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenRepositoryReturnsNull_RollsBsackTransaction()
    {
        // Arrange
        var reserva = CrearReserva();
        var cliente = CrearCliente();
        var codigo = reserva.CodigoRefencia!;

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            1
        );

        var oficina = new Oficina
        {
            Horario = "09:00-18:00"
        };

        var vehiculo = new Vehiculo
        {
            Id = reserva.VehiculoId,
            Modelo = "Modelo de prueba"
        };

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(null!));

        _repository
            .Setup(r => r.GetOficinaById(
                1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(oficina);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                reserva.VehiculoId!,
                request.FechaRecogida,
                request.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<Vehiculo, DomainError>(vehiculo));

        _repository
            .Setup(r => r.UpdateFechasAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateFechasAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.SaveChangesAsync(),
            Times.Never);

        _unitOfWork.Verify(
            u => u.CommitTransactionAsync(),
            Times.Never);

        _repository.Verify(
            r => r.UpdateFechasAsync(
                codigo,
                request,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static LineaReserva CrearLineaReserva(
        TipoPrecio tipoPrecio = TipoPrecio.Diario,
        decimal precioUnitario = 50m,
        int cantidad = 5)
    {
        var linea = new LineaReserva
        {
            Id = 1,
            ReservaId = 10,
            Tipo = TipoLinea.Vehiculo,
            Concepto = "Alquiler de vehículo",
            Cantidad = cantidad,
            PrecioUnitario = precioUnitario,
            TipoPrecio = tipoPrecio
        };

        linea.CalcularSubtotal();

        return linea;
    }

    private static Reserva CrearReservaConLineas(
        Estado estado = Estado.Pendiente)
    {
        var reserva = CrearReserva();

        reserva.Estado = estado;
        reserva.Lineas =
        [
            CrearLineaReserva(TipoPrecio.Diario, 50m, 5),
            CrearLineaReserva(TipoPrecio.Unico, 30m, 1)
        ];

        return reserva;
    }

    private static UsuarioDetalleDto CrearUsuarioDetalle()
    {
        return new UsuarioDetalleDto(
            Id: 20,
            Email: "test@alquiler.com",
            NombreYApellidos: "Juan Pérez",
            Telefono: "600123456",
            Rol: "Cliente",
            TipoUsuario: "Cliente",
            IsActivo: true,
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: null,
            DeletedAt: null
        );
    }

    private void ConfigurarDependenciasUpdateFechas(
        Reserva reserva,
        ReservaUpdateFechaRequestDto request,
        Reserva? respuestaActualizacion = null)
    {
        var cliente = CrearCliente();

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(
                    CrearUsuarioDetalle()));

        _repository
            .Setup(r => r.GetOficinaById(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oficina
            {
                Horario = "09:00-18:00"
            });

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                reserva.VehiculoId!,
                request.FechaRecogida,
                request.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<Vehiculo, DomainError>(CrearVehiculo()));

        _repository
            .Setup(r => r.UpdateFechasAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuestaActualizacion);
    }

    private void ConfigurarEscenarioUpdateFechas(
        Reserva reserva,
        Reserva response,
        ReservaUpdateFechaRequestDto request,
        decimal nuevoTotal)
    {
        var cliente = CrearCliente();

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(
                    CrearUsuarioDetalle()));

        _repository
            .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oficina
            {
                Horario = "09:00-18:00"
            });

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                reserva.VehiculoId!,
                request.FechaRecogida,
                request.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<Vehiculo, DomainError>(
                    new Vehiculo
                    {
                        Id = reserva.VehiculoId,
                        Modelo = "Modelo de prueba"
                    }));

        _repository
            .Setup(r => r.UpdateFechasAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _lineaService
            .Setup(s => s.CalculateTotalByLineas(response.Lineas))
            .Returns(nuevoTotal);
    }

    private static Reserva CrearRespuestaUpdateFechas(
        Reserva reserva,
        ReservaUpdateFechaRequestDto request)
    {
        var response = CrearReserva(reserva.Id);

        response.CodigoRefencia = reserva.CodigoRefencia;
        response.ClienteId = reserva.ClienteId;
        response.VehiculoId = reserva.VehiculoId;
        response.Estado = reserva.Estado;
        response.PrecioTotal = reserva.PrecioTotal;

        response.FechaRecogida = request.FechaRecogida;
        response.FechaDevolucion = request.FechaDevolucion;

        response.Lineas =
        [
            CrearLineaReserva(TipoPrecio.Diario, 50m, 5),
            CrearLineaReserva(TipoPrecio.Unico, 30m, 1)
        ];

        return response;
    }
    [Test]
    public async Task UpdateFechasAsync_ReservaPendiente_CreaPagoInicial()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Pendiente);

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            reserva.RowVersion
        );

        var nuevoTotal = 230m;
        var response = CrearRespuestaUpdateFechas(reserva, request);

        ConfigurarEscenarioUpdateFechas(
            reserva,
            response,
            request,
            nuevoTotal);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                reserva.PrecioTotal,
                TipoOperacionPago.PagoInicial,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<PagoResponseDto, DomainError>(null!));

        // Act
        var result = await _service.UpdateFechasAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _pagoService.Verify(p => p.CrearPagoAsync(
            reserva.Id,
            reserva.PrecioTotal,
            TipoOperacionPago.PagoInicial,
            It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }

    [Test]
    public async Task UpdateFechasAsync_ReservaConfirmada_AumentaPrecio_CreaPagoAdicional()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Confirmada);

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            reserva.RowVersion);

        var response = CrearRespuestaUpdateFechas(reserva, request);

        ConfigurarEscenarioUpdateFechas(reserva, response, request, 300m);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                50m,
                TipoOperacionPago.PagoAdicional,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<PagoResponseDto, DomainError>(null!));

        // Act
        var result = await _service.UpdateFechasAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _pagoService.Verify(p => p.CrearPagoAsync(
            reserva.Id,
            50m,
            TipoOperacionPago.PagoAdicional,
            It.IsAny<CancellationToken>()), Times.Once);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }

    [Test]
    public async Task UpdateFechasAsync_ReservaConfirmada_ReducePrecio_CreaDevolucionParcial()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Confirmada);

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            reserva.RowVersion);

        var response = CrearRespuestaUpdateFechas(reserva, request);

        ConfigurarEscenarioUpdateFechas(reserva, response, request, 200m);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                50m,
                TipoOperacionPago.DevolucionParcial,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<PagoResponseDto, DomainError>(null!));

        // Act
        var result = await _service.UpdateFechasAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _pagoService.Verify(p => p.CrearPagoAsync(
            reserva.Id,
            50m,
            TipoOperacionPago.DevolucionParcial,
            It.IsAny<CancellationToken>()), Times.Once);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }

    [Test]
    public async Task UpdateFechasAsync_ReservaConfirmada_MismoPrecio_NoCreaPago()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Confirmada);

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            reserva.RowVersion);

        var response = CrearRespuestaUpdateFechas(reserva, request);

        ConfigurarEscenarioUpdateFechas(reserva, response, request, 250m);

        // Act
        var result = await _service.UpdateFechasAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _pagoService.Verify(p => p.CrearPagoAsync(
            It.IsAny<long>(),
            It.IsAny<decimal>(),
            It.IsAny<TipoOperacionPago>(),
            It.IsAny<CancellationToken>()), Times.Never);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }
    [Test]
    public async Task UpdateFechasAsync_FallaCreacionPago_DevuelveErrorYHaceRollback()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Pendiente);

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            reserva.RowVersion);

        var response = CrearRespuestaUpdateFechas(reserva, request);

        ConfigurarEscenarioUpdateFechas(
            reserva, response, request, 300m);

        var error = NotFoundError.Messagee("Error al crear el pago");

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                reserva.PrecioTotal,
                TipoOperacionPago.PagoInicial,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure<PagoResponseDto, DomainError>(error));

        // Act
        var result = await _service.UpdateFechasAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(error));

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_ExcepcionAlCrearPago_HaceRollbackYPropagaExcepcion()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Pendiente);

        var request = new ReservaUpdateFechaRequestDto(
            new DateTime(2026, 12, 14, 10, 0, 0),
            new DateTime(2026, 12, 18, 10, 0, 0),
            reserva.RowVersion);

        var response = CrearRespuestaUpdateFechas(reserva, request);

        ConfigurarEscenarioUpdateFechas(
            reserva, response, request, 300m);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                reserva.PrecioTotal,
                TipoOperacionPago.PagoInicial,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error inesperado"));

        // Act
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.UpdateFechasAsync(
                reserva.CodigoRefencia!,
                request));

        // Assert
        Assert.That(exception!.Message, Is.EqualTo("Error inesperado"));

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_ReservaNoExiste_DevuelveNotFound()
    {
        // Arrange
        const string codigo = "RES-NO-EXISTE";

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            1);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateStatusAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _repository.Verify(
            r => r.UpdateStatusAsync(
                It.IsAny<string>(),
                It.IsAny<ReservaUpdateStatusRequestDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_TransicionNoValida_DevuelveError()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Finalizada;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            reserva.RowVersion);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.UpdateStatusAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_TransicionValida_ActualizaEstado()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Pendiente;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            reserva.RowVersion);

        var response = CrearReserva();
        response.Estado = Estado.Confirmada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        // Act
        var result = await _service.UpdateStatusAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);

        _vehiculoRepository.Verify(
            v => v.UpdateEstado(
                reserva.VehiculoId!,
                EstadoEnum.Reservado,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateStatusAsync_IdNoExiste_DevuelveNotFound()
    {
        // Arrange
        const long id = 999;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            1);

        _repository
            .Setup(r => r.GetByIdAsync(
                id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateStatusAsync(id, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_EsInterno_UtilizaRowVersionActual()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Pendiente;
        reserva.RowVersion = 5;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            1);

        _repository
            .Setup(r => r.GetByIdAsync(
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.Is<ReservaUpdateStatusRequestDto>(
                    x => x.RowVersion == 5 && x.Estado == Estado.Confirmada),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var response = CrearReserva();
                response.Estado = Estado.Confirmada;
                return response;
            });

        // Act
        var result = await _service.UpdateStatusAsync(
            reserva.Id,
            request,
            esInterno: true);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _repository.Verify(
            r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.Is<ReservaUpdateStatusRequestDto>(
                    x => x.RowVersion == 5),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task UpdateStatusAsync_RepositorioDevuelveNull_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Pendiente;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            reserva.RowVersion);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateStatusAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_CancelacionConOtrasReservasActivas_MantieneVehiculoReservado()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Cancelada,
            reserva.RowVersion);

        var response = CrearReserva();
        response.Estado = Estado.Cancelada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _repository
            .Setup(r => r.ExistsReservasActivasAsync(
                reserva.VehiculoId!,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _service.UpdateStatusAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _vehiculoRepository.Verify(
            v => v.UpdateEstado(
                reserva.VehiculoId!,
                EstadoEnum.Reservado,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }

    [Test]
    public async Task UpdateStatusAsync_ExcepcionDuranteActualizacion_HaceRollbackYPropaga()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Pendiente;

        var request = new ReservaUpdateStatusRequestDto(
            Estado.Confirmada,
            reserva.RowVersion);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de actualización"));

        // Act
        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _service.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                request));

        // Assert
        Assert.That(exception!.Message, Is.EqualTo("Error de actualización"));

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }

    [Test]
    public async Task ConfirmarRecogidaAsync_ReservaNoExiste_DevuelveNotFound()
    {
        // Arrange
        const string codigo = "RES-NO-EXISTE";

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.ConfirmarRecogidaAsync(codigo);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ConfirmarRecogidaAsync_TransicionNoValida_DevuelveError()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Pendiente;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.ConfirmarRecogidaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _repository.Verify(
            r => r.UpdateStatusAsync(
                It.IsAny<string>(),
                It.IsAny<ReservaUpdateStatusRequestDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ConfirmarRecogidaAsync_ActualizacionDevuelveNull_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.Is<ReservaUpdateStatusRequestDto>(
                    x => x.Estado == Estado.EnCurso &&
                        x.RowVersion == reserva.RowVersion),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.ConfirmarRecogidaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }
    [Test]
    public async Task ConfirmarRecogidaAsync_RecogidaCorrecta_ActualizaYRegistraEvento()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;
        reserva.Lineas =
        [
            new LineaReserva
            {
                Tipo = TipoLinea.Poliza,
                Concepto = "Seguro básico"
            }
        ];

        var response = CrearReserva();
        response.Estado = Estado.EnCurso;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.Is<ReservaUpdateStatusRequestDto>(
                    x => x.Estado == Estado.EnCurso &&
                        x.RowVersion == reserva.RowVersion),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var cliente = CrearCliente();

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(
                    CrearUsuarioDetalle()));

        // Act
        var result = await _service.ConfirmarRecogidaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _vehiculoRepository.Verify(
            v => v.UpdateEstado(
                reserva.VehiculoId!,
                EstadoEnum.EnAlquiler,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);

        _reservaEventoService.Verify(
            s => s.RegistrarEventoAsync(
                It.Is<ReservaEvento>(e =>
                    e.TipoEvento == "VehiculoRecogido" &&
                    e.ReservaId == reserva.Id &&
                    e.Polizas.Contains("Seguro básico"))),
            Times.Once);
    }

    [Test]
    public async Task ConfirmarDevolucionAsync_ReservaNoExiste_DevuelveNotFound()
    {
        // Arrange
        const string codigo = "RES-NO-EXISTE";

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.ConfirmarDevolucionAsync(codigo);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ConfirmarDevolucionAsync_TransicionNoValida_DevuelveError()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.ConfirmarDevolucionAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ConfirmarDevolucionAsync_ActualizacionDevuelveNull_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.EnCurso;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.Is<ReservaUpdateStatusRequestDto>(
                    x => x.Estado == Estado.Finalizada &&
                        x.RowVersion == reserva.RowVersion),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.ConfirmarDevolucionAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }
    private void ConfigurarNotificacionCambioEstado(Reserva reserva)
    {
        var cliente = CrearCliente();

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);

        _usuarioService
            .Setup(s => s.GetByIdAsync(
                cliente.IdUsuario,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<UsuarioDetalleDto, DomainError>(
                    CrearUsuarioDetalle()));
    }
    [Test]
    public async Task ConfirmarDevolucionAsync_ExistenOtrasReservas_MantieneVehiculoReservado()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.EnCurso;

        var response = CrearReserva();
        response.Estado = Estado.Finalizada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.IsAny<ReservaUpdateStatusRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _repository
            .Setup(r => r.ExistsReservasActivasAsync(
                reserva.VehiculoId!,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        ConfigurarNotificacionCambioEstado(reserva);

        // Act
        var result = await _service.ConfirmarDevolucionAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _vehiculoRepository.Verify(
            v => v.UpdateEstado(
                reserva.VehiculoId!,
                EstadoEnum.Reservado,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);

        _reservaEventoService.Verify(
            s => s.RegistrarEventoAsync(
                It.Is<ReservaEvento>(e =>
                    e.TipoEvento == "VehiculoDevuelto" &&
                    e.ReservaId == reserva.Id)),
            Times.Once);
    }

    [Test]
    public async Task CancelarReservaAsync_ReservaNoExiste_DevuelveNotFound()
    {
        // Arrange
        const string codigo = "RES-NO-EXISTE";

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.CancelarReservaAsync(codigo);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task CancelarReservaAsync_TransicionNoValida_DevuelveError()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.EnCurso;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        var result = await _service.CancelarReservaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task CancelarReservaAsync_ActualizacionDevuelveNull_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.IsAny<ReservaUpdateStatusRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.CancelarReservaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);

        _pagoService.Verify(
            p => p.CrearPagoAsync(
                It.IsAny<long>(),
                It.IsAny<decimal>(),
                It.IsAny<TipoOperacionPago>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task CancelarReservaAsync_CancelacionCorrecta_CreaDevolucionYLiberaVehiculo()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;

        var response = CrearReserva();
        response.Estado = Estado.Cancelada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.IsAny<ReservaUpdateStatusRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _repository
            .Setup(r => r.ExistsReservasActivasAsync(
                reserva.VehiculoId!,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                reserva.PrecioTotal,
                TipoOperacionPago.DevolucionTotal,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<PagoResponseDto, DomainError>(null!));

        ConfigurarNotificacionCambioEstado(reserva);

        // Act
        var result = await _service.CancelarReservaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _pagoService.Verify(
            p => p.CrearPagoAsync(
                reserva.Id,
                reserva.PrecioTotal,
                TipoOperacionPago.DevolucionTotal,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _vehiculoRepository.Verify(
            v => v.UpdateEstado(
                reserva.VehiculoId!,
                EstadoEnum.Disponible,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _reservaEventoService.Verify(
            s => s.RegistrarEventoAsync(
                It.Is<ReservaEvento>(e =>
                    e.TipoEvento == "ReservaCancelada" &&
                    e.ReservaId == reserva.Id)),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }
    [Test]
    public async Task CancelarReservaAsync_FallaDevolucion_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;

        var response = CrearReserva();
        response.Estado = Estado.Cancelada;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _repository
            .Setup(r => r.UpdateStatusAsync(
                reserva.CodigoRefencia!,
                It.IsAny<ReservaUpdateStatusRequestDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _repository
            .Setup(r => r.ExistsReservasActivasAsync(
                reserva.VehiculoId!,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var error = NotFoundError.Messagee("Error al realizar la devolución");

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                reserva.PrecioTotal,
                TipoOperacionPago.DevolucionTotal,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure<PagoResponseDto, DomainError>(error));

        // Act
        var result = await _service.CancelarReservaAsync(
            reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(error));

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }

    [Test]
    public async Task UpdateVehicleAsync_ReservaNoExiste_DevuelveNotFound()
    {
        // Arrange
        const string codigo = "RES-NO-EXISTE";

        var request = new ReservaUpdateVehicleRequestDto(
            "VEH-002", 1);

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                codigo,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateVehicleAsync(codigo, request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateVehicleAsync_VehiculoNoDisponible_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        var request = new ReservaUpdateVehicleRequestDto(
            "VEH-002", reserva.RowVersion);

        var error = NotFoundError.Messagee("Vehículo no disponible");

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                request.VehiculoId,
                reserva.FechaRecogida,
                reserva.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure<Vehiculo, DomainError>(error));

        // Act
        var result = await _service.UpdateVehicleAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(error));

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _repository.Verify(
            r => r.UpdateVehicleAsync(
                It.IsAny<string>(),
                It.IsAny<ReservaUpdateVehicleRequestDto>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task UpdateVehicleAsync_ActualizacionDevuelveNull_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        var request = new ReservaUpdateVehicleRequestDto(
            "VEH-002", reserva.RowVersion);

        var vehiculo = new Vehiculo
        {
            Id = request.VehiculoId,
            Modelo = "Modelo nuevo",
            precioPorDia = 60m
        };

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                request.VehiculoId,
                reserva.FechaRecogida,
                reserva.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<Vehiculo, DomainError>(vehiculo));

        _repository
            .Setup(r => r.UpdateVehicleAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        var result = await _service.UpdateVehicleAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsFailure, Is.True);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }
    [Test]
    public async Task UpdateVehicleAsync_ActualizacionCorrecta_CreaPagoYConfirmaTransaccion()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Pendiente);
        reserva.PrecioTotal = 250m;

        var request = new ReservaUpdateVehicleRequestDto(
            "VEH-002", reserva.RowVersion);

        var vehiculo = new Vehiculo
        {
            Id = request.VehiculoId,
            Modelo = "Modelo nuevo",
            precioPorDia = 60m
        };

        var response = CrearReserva();
        response.PrecioTotal = 300m;
        response.VehiculoId = request.VehiculoId;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                request.VehiculoId,
                reserva.FechaRecogida,
                reserva.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<Vehiculo, DomainError>(vehiculo));

        _repository
            .Setup(r => r.UpdateVehicleAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _lineaService
            .Setup(s => s.CalculateTotalByLineas(reserva.Lineas))
            .Returns(300m);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                response.Id,
                response.PrecioTotal,
                TipoOperacionPago.PagoInicial,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<PagoResponseDto, DomainError>(null!));

        ConfigurarNotificacionCambioEstado(reserva);

        // Act
        var result = await _service.UpdateVehicleAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsSuccess, Is.True);

        _pagoService.Verify(
            p => p.CrearPagoAsync(
                response.Id,
                response.PrecioTotal,
                TipoOperacionPago.PagoInicial,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
    }

    [Test]
    public async Task UpdateVehicleAsync_FallaCreacionPago_HaceRollback()
    {
        // Arrange
        var reserva = CrearReservaConLineas(Estado.Pendiente);
        reserva.PrecioTotal = 250m;

        var request = new ReservaUpdateVehicleRequestDto(
            "VEH-002", reserva.RowVersion);

        var vehiculo = new Vehiculo
        {
            Id = request.VehiculoId,
            Modelo = "Modelo nuevo",
            precioPorDia = 60m
        };

        var response = CrearReserva();
        response.PrecioTotal = 300m;
        response.VehiculoId = request.VehiculoId;

        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(
                reserva.CodigoRefencia!,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        _disponibilidadService
            .Setup(s => s.EstaDisponibleAsync(
                request.VehiculoId,
                reserva.FechaRecogida,
                reserva.FechaDevolucion,
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<Vehiculo, DomainError>(vehiculo));

        _repository
            .Setup(r => r.UpdateVehicleAsync(
                reserva.CodigoRefencia!,
                request,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        _lineaService
            .Setup(s => s.CalculateTotalByLineas(reserva.Lineas))
            .Returns(300m);

        var error = NotFoundError.Messagee("Error al crear el pago");

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                response.Id,
                response.PrecioTotal,
                TipoOperacionPago.PagoInicial,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Failure<PagoResponseDto, DomainError>(error));

        // Act
        var result = await _service.UpdateVehicleAsync(
            reserva.CodigoRefencia!,
            request);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(error));

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Never);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Never);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ExistsAsync_DevuelveResultadoDelRepositorio(bool existe)
    {
        // Arrange
        const long id = 10;

        _repository
            .Setup(r => r.ExistsAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existe);

        // Act
        var result = await _service.ExistsAsync(id);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(existe));
    }
    [Test]
    public async Task ProcesarReservasPendientesAsync_SinReservas_NoRealizaOperaciones()
    {
        // Arrange
        _repository
            .Setup(r => r.GetReservasNoPresentadasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva>());

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _pagoService.Verify(
            p => p.CrearPagoAsync(
                It.IsAny<long>(),
                It.IsAny<decimal>(),
                It.IsAny<TipoOperacionPago>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ProcesarReservasPendientesAsync_ReservaYaNoExiste_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();

        _repository
            .Setup(r => r.GetReservasNoPresentadasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva> { reserva });

        _repository
            .Setup(r => r.GetByIdAsync(
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva?)null);

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        _unitOfWork.Verify(
            u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(u => u.CommitTransactionAsync(
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ProcesarReservasPendientesAsync_ReservaNoPresentada_ActualizaEstadoYCreaPago()
    {
        // Arrange
        var reserva = CrearReserva();
        var ahora = DateTime.UtcNow;

        reserva.Estado = Estado.Confirmada;
        reserva.FechaRecogida = ahora.AddDays(-6);
        reserva.FechaDevolucion = ahora.AddDays(-1);
        reserva.PrecioTotal = 250m;

        var cliente = CrearCliente();

        reserva.Cliente = cliente;
        reserva.Vehiculo = new Vehiculo
        {
            Id = reserva.VehiculoId,
            Modelo = "Modelo test",
            Estado = EstadoEnum.EnAlquiler
        };

        var reservaActual = reserva;

        _repository
            .Setup(r => r.GetReservasNoPresentadasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva> { reserva });

        _repository
            .Setup(r => r.GetByIdAsync(
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reservaActual);

        _pagoService
            .Setup(p => p.CrearPagoAsync(
                reserva.Id,
                200m,
                TipoOperacionPago.PagoAdicional,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Result.Success<PagoResponseDto, DomainError>(null!));

        ConfigurarNotificacionCambioEstado(reservaActual);

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        Assert.That(reservaActual.Estado, Is.EqualTo(Estado.NoPresentado));

        _pagoService.Verify(
            p => p.CrearPagoAsync(
                reserva.Id,
                200m,
                TipoOperacionPago.PagoAdicional,
                It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationService.Verify(
            n => n.NotifyUserAsync(
                cliente.IdUsuario.ToString(),
                It.IsAny<ResourceNotification<string>>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _unitOfWork.Verify(
            u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task ProcesarReservasPendientesAsync_NoHaSuperadoUnaHora_HaceRollback()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.Estado = Estado.Confirmada;
        reserva.FechaRecogida = DateTime.UtcNow.AddMinutes(-30);

        _repository
            .Setup(r => r.GetReservasNoPresentadasAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva> { reserva });

        _repository
            .Setup(r => r.GetByIdAsync(
                reserva.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        _unitOfWork.Verify(
            u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _pagoService.Verify(
            p => p.CrearPagoAsync(
                It.IsAny<long>(),
                It.IsAny<decimal>(),
                It.IsAny<TipoOperacionPago>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        Assert.That(reserva.Estado, Is.EqualTo(Estado.Confirmada));
    }

    [Test]
    public async Task ProcesarDevolucionesTardiasAsync_SinReservas_NoRealizaOperaciones()
    {
        // Arrange
        _repository
            .Setup(r => r.GetReservasConDevolucionTardiaAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva>());

        // Act
        await _service.ProcesarDevolucionesTardiasAsync();

        // Assert
        _pagoService.Verify(
            p => p.CrearOActualizarPagoTardioAsync(
                It.IsAny<long>(),
                It.IsAny<decimal>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Test]
    public async Task ProcesarDevolucionesTardiasAsync_ReservaRetrasada_CalculaImporteCorrecto()
    {
        // Arrange
        var reserva = CrearReserva();

        reserva.FechaDevolucion = DateTime.UtcNow
            .AddDays(-2)
            .AddHours(-6);

        reserva.Lineas =
        [
            CrearLineaReserva(TipoPrecio.Diario, 30m, 1),
            CrearLineaReserva(TipoPrecio.Diario, 20m, 1),
            CrearLineaReserva(TipoPrecio.Unico, 100m, 1)
        ];

        var cliente = CrearCliente();
        cliente.Usuario.Email = "cliente@test.com";
        reserva.Cliente = cliente;

        _repository
            .Setup(r => r.GetReservasConDevolucionTardiaAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva> { reserva });

        // Act
        await _service.ProcesarDevolucionesTardiasAsync();

        // Assert
        _pagoService.Verify(
            p => p.CrearOActualizarPagoTardioAsync(
                reserva.Id,
                150m,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task ProcesarDevolucionesTardiasAsync_VariasReservas_ProcesaTodas()
    {
        // Arrange
        var reserva1 = CrearReserva(10);
        var reserva2 = CrearReserva(11);

        foreach (var reserva in new[] { reserva1, reserva2 })
        {
            reserva.FechaDevolucion = DateTime.UtcNow.AddDays(-2);
            reserva.Lineas =
            [
                CrearLineaReserva(TipoPrecio.Diario, 40m, 1)
            ];

            var cliente = CrearCliente();
            cliente.Usuario.Email = "cliente@test.com";
            reserva.Cliente = cliente;
        }

        _repository
            .Setup(r => r.GetReservasConDevolucionTardiaAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva> { reserva1, reserva2 });

        // Act
        await _service.ProcesarDevolucionesTardiasAsync();

        // Assert
        _pagoService.Verify(
            p => p.CrearOActualizarPagoTardioAsync(
                reserva1.Id,
                It.IsAny<decimal>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _pagoService.Verify(
            p => p.CrearOActualizarPagoTardioAsync(
                reserva2.Id,
                It.IsAny<decimal>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task ProcesarDevolucionesTardiasAsync_LineaDiaria_UtilizaPrecioUnitario()
    {
        // Arrange
        var reserva = CrearReserva();

        reserva.FechaDevolucion = DateTime.UtcNow.AddDays(-1);

        reserva.Lineas =
        [
            CrearLineaReserva(TipoPrecio.Diario, 50m, 5)
        ];

        var cliente = CrearCliente();
        cliente.Usuario.Email = "cliente@test.com";
        reserva.Cliente = cliente;

        _repository
            .Setup(r => r.GetReservasConDevolucionTardiaAsync(
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Reserva> { reserva });

        // Act
        await _service.ProcesarDevolucionesTardiasAsync();

        // Assert
        _pagoService.Verify(
            p => p.CrearOActualizarPagoTardioAsync(
                reserva.Id,
                It.Is<decimal>(importe => importe > 0m && importe < 250m),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
    [Test]
    public async Task ProcesarVehiculosNoDisponiblesAsync_DebeRegistrarIncidencias()
    {
        // Arrange
        var reserva1 = CrearReserva();
        var reserva2 = CrearReserva(11);

        foreach (var reserva in new[] { reserva1, reserva2 })
        {
            var cliente = new Cliente
            {
                Id = 50,
                IdUsuario = 20,
                Nombre = "Juan",
                Apellidos = "Pérez",
                FechaNacimiento = new DateTime(1995, 5, 10),
                IsActivo = true,
                CreatedAt = DateTime.UtcNow,
                Usuario = new Usuario { Email = "test@test.com" }
            };

            reserva.Cliente = cliente;
        }

        _repository
            .Setup(r => r.GetReservasConVehiculoNoDisponibleAsync(
                It.IsAny<DateTime>(),
                It.IsAny<DateTime>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([reserva1, reserva2]);

        // Act
        await _service.ProcesarVehiculosNoDisponiblesAsync();

        // Assert
        var incidencias = _incidenciaService.GetAll();

        Assert.Multiple(() =>
        {
            Assert.That(incidencias, Has.Count.EqualTo(2));

            Assert.That(
                incidencias.Values,
                Has.Some.Matches<IncidenciaReserva>(
                    i => i.ReservaId == reserva1.Id &&
                        i.Tipo == TipoIncidencia.VehiculoNoDisponible));

            Assert.That(
                incidencias.Values,
                Has.Some.Matches<IncidenciaReserva>(
                    i => i.ReservaId == reserva2.Id &&
                        i.Tipo == TipoIncidencia.VehiculoNoDisponible));
        });
    }

    [Test]
    public async Task ProcesarReservasPendientesDePagoAsync_SinReservasCaducadas_NoDebeGuardarNiNotificar()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.FechaExpiracionPago = DateTime.UtcNow.AddHours(1);

        _repository
            .Setup(r => r.GetReservasPendientesDePagoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([reserva]);

        // Act
        await _service.ProcesarReservasPendientesDePagoAsync();

        // Assert
        Assert.That(reserva.Estado, Is.EqualTo(Estado.Pendiente));

        _unitOfWork.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Never);

        _notificationService.Verify(
            n => n.NotifyUserAsync(
                It.IsAny<string>(),
                It.IsAny<ResourceNotification<string>>()),
            Times.Never);
    }

    [Test]
    public async Task ProcesarReservasPendientesDePagoAsync_ReservaCaducada_DebeActualizarYNotificar()
    {
        // Arrange
        var reserva = CrearReserva();
        reserva.FechaExpiracionPago = DateTime.UtcNow.AddMinutes(-10);
        reserva.Cliente = CrearCliente();
        reserva.Vehiculo = new Vehiculo
        {
            Id = reserva.VehiculoId,
            Matricula = "1234ABC"
        };

        _repository
            .Setup(r => r.GetReservasPendientesDePagoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([reserva]);

        // Evitamos entrar en el envío de email en este test.
        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                reserva.ClienteId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        await _service.ProcesarReservasPendientesDePagoAsync();

        // Assert
        Assert.That(reserva.Estado, Is.EqualTo(Estado.Caducada));

        _unitOfWork.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationService.Verify(
            n => n.NotifyUserAsync(
                reserva.Cliente.IdUsuario.ToString(),
                It.Is<ResourceNotification<string>>(
                    notification => notification.Action == "Caducada")),
            Times.Once);
    }
    [Test]
    public async Task ProcesarReservasPendientesDePagoAsync_VariasReservas_DebeCaducarSoloLasExpiradas()
    {
        // Arrange
        var caducada1 = CrearReserva(10);
        caducada1.FechaExpiracionPago = DateTime.UtcNow.AddMinutes(-20);
        caducada1.Cliente = CrearCliente();
        caducada1.Vehiculo = new Vehiculo
        {
            Id = caducada1.VehiculoId,
            Matricula = "1111AAA"
        };

        var caducada2 = CrearReserva(11);
        caducada2.FechaExpiracionPago = DateTime.UtcNow.AddMinutes(-10);
        caducada2.Cliente = CrearCliente();
        caducada2.Vehiculo = new Vehiculo
        {
            Id = caducada2.VehiculoId,
            Matricula = "2222BBB"
        };

        var pendiente = CrearReserva(12);
        pendiente.FechaExpiracionPago = DateTime.UtcNow.AddHours(1);

        _repository
            .Setup(r => r.GetReservasPendientesDePagoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([caducada1, caducada2, pendiente]);

        _clienteRepository
            .Setup(r => r.FindByIdAsync(
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        await _service.ProcesarReservasPendientesDePagoAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(caducada1.Estado, Is.EqualTo(Estado.Caducada));
            Assert.That(caducada2.Estado, Is.EqualTo(Estado.Caducada));
            Assert.That(pendiente.Estado, Is.EqualTo(Estado.Pendiente));
        });

        _unitOfWork.Verify(
            u => u.SaveChangesAsync(It.IsAny<CancellationToken>()),
            Times.Once);

        _notificationService.Verify(
            n => n.NotifyUserAsync(
                It.IsAny<string>(),
                It.IsAny<ResourceNotification<string>>()),
            Times.Exactly(2));
    }
}