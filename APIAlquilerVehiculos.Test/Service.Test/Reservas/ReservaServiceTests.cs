// using APIAlquilerVehiculos.Entities;
// using APIAlquilerVehiculos.Errors.Common;
// using APIAlquilerVehiculos.Models;
// using APIAlquilerVehiculos.Repositories.Pagos;
// using APIAlquilerVehiculos.Repositories.Clientes;
// using APIAlquilerVehiculos.Repositories.Vehiculos;
// using APIAlquilerVehiculos.Services.Cassandra;
// using APIAlquilerVehiculos.Services.Email;
// using APIAlquilerVehiculos.Services.Usuarios;
// using CSharpFunctionalExtensions;
// using Microsoft.Extensions.Logging;
// using Moq;
// using NUnit.Framework;
// using APIAlquilerVehiculos.Models.Reservas;
// using APIAlquilerVehiculos.Models.Usuarios;
// using APIAlquilerVehiculos.Models.Enums;
// using APIAlquilerVehiculos.Dtos.Usuarios;

// [TestFixture]
// public class ReservaServiceTests
// {
//     private Mock<IReservaRepository> _repository = null!;
//     private Mock<ILogger<ReservaService>> _logger = null!;
//     private Mock<IUnitOfWork> _unitOfWork = null!;
//     private Mock<ILineaReservaService> _lineaService = null!;
//     private Mock<ILineaReservaFactory> _lineaReservaFactory = null!;
//     private Mock<IDisponibilidadService> _disponibilidadService = null!;
//     private Mock<IVehiculosRepository> _vehiculoRepository = null!;
//     private Mock<IClienteRepository> _clienteRepository = null!;
//     private Mock<IRecargoRepository> _recargoRepository = null!;
//     private Mock<INotificationService> _notificationService = null!;
//     private Mock<IReservaEventoService> _reservaEventoService = null!;
//     private Mock<INotificationEmailService> _notificationEmailService = null!;
//     private Mock<IUsuarioService> _usuarioService = null!;
//     private Mock<IPagoRepository> _pagoRepository = null!;

//     private IncidenciaService _incidenciaService = null!;
//     private ReservaService _service = null!;

//     [SetUp]
//     public void SetUp()
//     {
//         _repository = new Mock<IReservaRepository>();
//         _logger = new Mock<ILogger<ReservaService>>();
//         _unitOfWork = new Mock<IUnitOfWork>();
//         _lineaService = new Mock<ILineaReservaService>();
//         _lineaReservaFactory = new Mock<ILineaReservaFactory>();
//         _disponibilidadService = new Mock<IDisponibilidadService>();
//         _vehiculoRepository = new Mock<IVehiculosRepository>();
//         _clienteRepository = new Mock<IClienteRepository>();
//         _recargoRepository = new Mock<IRecargoRepository>();
//         _notificationService = new Mock<INotificationService>();
//         _reservaEventoService = new Mock<IReservaEventoService>();
//         _notificationEmailService = new Mock<INotificationEmailService>();
//         _usuarioService = new Mock<IUsuarioService>();
//         _pagoRepository = new Mock<IPagoRepository>();

//         _incidenciaService = new IncidenciaService();

//         _service = new ReservaService(
//             _repository.Object,
//             _logger.Object,
//             _unitOfWork.Object,
//             _lineaService.Object,
//             _lineaReservaFactory.Object,
//             _disponibilidadService.Object,
//             _vehiculoRepository.Object,
//             _clienteRepository.Object,
//             _incidenciaService,
//             _recargoRepository.Object,
//             _notificationService.Object,
//             _reservaEventoService.Object,
//             _notificationEmailService.Object,
//             _usuarioService.Object,
//             _pagoRepository.Object
//         );
//     }

//     private static Reserva CrearReservaValida()
//     {
//         return new Reserva
//         {
//             Id = 1,
//             CodigoRefencia = "ABC123"
//         };
//     }

//     private static Cliente CrearClienteValido()
//     {
//         return new Cliente
//         {
//             Id = 10,
//             IdUsuario = 20,
//             Nombre = "Cliente de prueba",
//             Apellidos = "Apellidos mano",
//             IsActivo = true

//         };
//     }

//     // =========================================================
//     // GET BY ID
//     // =========================================================

//     [Test]
//     public async Task GetReservaByIdAsync_WhenExists_ReturnsSuccess()
//     {
//         // Arrange
//         var reserva = CrearReservaValida();

//         _repository
//             .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.GetReservaByIdAsync(1);

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value.Id, Is.EqualTo(reserva.Id));
//         Assert.That(result.Value.CodigoRefencia, Is.EqualTo(reserva.CodigoRefencia));
//     }

//     [Test]
//     public async Task GetReservaByIdAsync_WhenNotExists_ReturnsFailure()
//     {
//         // Arrange
//         _repository
//             .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.GetReservaByIdAsync(1);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _repository.Verify(
//             r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()),
//             Times.Once);
//     }

//     // =========================================================
//     // GET BY ID FOR ME
//     // =========================================================

//     [Test]
//     public async Task GetReservaByIdForMeAsync_WhenClientAndReservationExist_ReturnsSuccess()
//     {
//         // Arrange
//         var cliente = CrearClienteValido();
//         var reserva = CrearReservaValida();

//         _clienteRepository
//             .Setup(r => r.FindByUserId(20, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         _repository
//             .Setup(r => r.GetByIdForMeAsync(
//                 cliente.Id,
//                 reserva.Id,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.GetReservaByIdForMeAsync(20, 1);

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value.Id, Is.EqualTo(reserva.Id));

//         _repository.Verify(
//             r => r.GetByIdForMeAsync(
//                 cliente.Id,
//                 reserva.Id,
//                 It.IsAny<CancellationToken>()),
//             Times.Once);
//     }

//     [Test]
//     public async Task GetReservaByIdForMeAsync_WhenClientDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         _clienteRepository
//             .Setup(r => r.FindByUserId(20, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.GetReservaByIdForMeAsync(20, 1);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _repository.Verify(
//             r => r.GetByIdForMeAsync(
//                 It.IsAny<long>(),
//                 It.IsAny<long>(),
//                 It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task GetReservaByIdForMeAsync_WhenReservationDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         var cliente = CrearClienteValido();

//         _clienteRepository
//             .Setup(r => r.FindByUserId(20, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         _repository
//             .Setup(r => r.GetByIdForMeAsync(
//                 cliente.Id,
//                 1,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.GetReservaByIdForMeAsync(20, 1);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }

//     // =========================================================
//     // GET BY REFERENCE
//     // =========================================================

//     [Test]
//     public async Task GetReservaByCodigoReferenciaAsync_WhenExists_ReturnsSuccess()
//     {
//         // Arrange
//         var reserva = CrearReservaValida();

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 "ABC123",
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.GetReservaByCodigoReferenciaAsync("ABC123");

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value.CodigoRefencia, Is.EqualTo("ABC123"));
//     }

//     [Test]
//     public async Task GetReservaByCodigoReferenciaAsync_WhenNotExists_ReturnsFailure()
//     {
//         // Arrange
//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 "ABC123",
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.GetReservaByCodigoReferenciaAsync("ABC123");

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }

//     // =========================================================
//     // GET BY REFERENCE FOR ME
//     // =========================================================

//     [Test]
//     public async Task GetReservaByCodigoReferenciaForMeAsync_WhenExists_ReturnsSuccess()
//     {
//         // Arrange
//         var cliente = CrearClienteValido();
//         var reserva = CrearReservaValida();

//         _clienteRepository
//             .Setup(r => r.FindByUserId(20, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaForMeAsync(
//                 cliente.Id,
//                 "ABC123",
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.GetReservaByCodigoReferenciaForMeAsync(
//             20,
//             "ABC123");

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value.CodigoRefencia, Is.EqualTo("ABC123"));
//     }

//     [Test]
//     public async Task GetReservaByCodigoReferenciaForMeAsync_WhenClientDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         _clienteRepository
//             .Setup(r => r.FindByUserId(20, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.GetReservaByCodigoReferenciaForMeAsync(
//             20,
//             "ABC123");

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _repository.Verify(
//             r => r.GetReservaByCodigoReferenciaForMeAsync(
//                 It.IsAny<long>(),
//                 It.IsAny<string>(),
//                 It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task GetReservaByCodigoReferenciaForMeAsync_WhenReservationDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         var cliente = CrearClienteValido();

//         _clienteRepository
//             .Setup(r => r.FindByUserId(20, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaForMeAsync(
//                 cliente.Id,
//                 "ABC123",
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.GetReservaByCodigoReferenciaForMeAsync(
//             20,
//             "ABC123");

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }

//     // =========================================================
//     // GET ALL
//     // =========================================================

//     [Test]
//     public async Task GetAllReservasAsync_WhenReservationsExist_ReturnsSuccessWithDtos()
//     {
//         // Arrange
//         var reservas = new List<Reserva>
//         {
//             CrearReservaValida(),
//             new()
//             {
//                 Id = 2,
//                 CodigoRefencia = "DEF456"
//             }
//         };

//         _repository
//             .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reservas);

//         // Act
//         var result = await _service.GetAllReservasAsync();

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value, Has.Count.EqualTo(2));
//     }

//     [Test]
//     public async Task GetAllReservasAsync_WhenNoReservations_ReturnsSuccessWithEmptyList()
//     {
//         // Arrange
//         _repository
//             .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
//             .ReturnsAsync(new List<Reserva>());

//         // Act
//         var result = await _service.GetAllReservasAsync();

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value, Is.Empty);
//     }

//     // =========================================================
//     // EXISTS
//     // =========================================================

//     [Test]
//     public async Task ExistsAsync_WhenReservationExists_ReturnsTrue()
//     {
//         // Arrange
//         _repository
//             .Setup(r => r.ExistsAsync(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(true);

//         // Act
//         var result = await _service.ExistsAsync(1);

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value, Is.True);
//     }

//     [Test]
//     public async Task ExistsAsync_WhenReservationDoesNotExist_ReturnsFalse()
//     {
//         // Arrange
//         _repository
//             .Setup(r => r.ExistsAsync(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(false);

//         // Act
//         var result = await _service.ExistsAsync(1);

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);
//         Assert.That(result.Value, Is.False);
//     }

//     [Test]
//     public async Task UpdateNotaAsync_ReservaExiste_DebeDevolverReservaActualizada()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.CodigoRefencia = codigo;
//         reserva.Notas = "Nota actualizada";

//         var request = new ReservaUpdateNotaRequestDto(
//             "Nota actualizada",
//             reserva.RowVersion);

//         _repository
//             .Setup(r => r.UpdateNotaAsync(
//                 codigo, request, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.UpdateNotaAsync(codigo, request);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value, Is.SameAs(reserva));
//             Assert.That(result.Value.Notas, Is.EqualTo("Nota actualizada"));
//         });

//         _repository.Verify(r => r.UpdateNotaAsync(
//             codigo, request, It.IsAny<CancellationToken>()), Times.Once);
//     }

//     [Test]
//     public async Task UpdateNotaAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var request = new ReservaUpdateNotaRequestDto("Nota actualizada", 1);

//         _repository
//             .Setup(r => r.UpdateNotaAsync(
//                 codigo, request, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.UpdateNotaAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }
//     [Test]
//     public async Task UpdateFechasAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var request = new ReservaUpdateFechaRequestDto
//         (
//             DateTime.UtcNow.AddDays(5),
//             DateTime.UtcNow.AddDays(7),
//             874
//         );

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_ClienteNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.ClienteId = 10;

//         var request = new ReservaUpdateFechaRequestDto
//         (
//             DateTime.UtcNow.AddDays(5),
//             DateTime.UtcNow.AddDays(7),
//             874
//         );

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _usuarioService.Verify(
//             u => u.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }
//     [Test]
//     public async Task UpdateStatusAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var request = new ReservaUpdateStatusRequestDto(
//             Estado.EnCurso, 1);

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.UpdateStatusAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateStatusAsync_TransicionNoValida_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Finalizada;

//         var request = new ReservaUpdateStatusRequestDto(
//             Estado.EnCurso, reserva.RowVersion);

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.UpdateStatusAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateStatusAsync_TransicionValida_DebeActualizarEstado()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Pendiente;
//         reserva.VehiculoId = "VEH001";

//         var actualizada = CrearReservaValida();
//         actualizada.Estado = Estado.Confirmada;
//         actualizada.VehiculoId = "VEH001";

//         var request = new ReservaUpdateStatusRequestDto(
//             Estado.Confirmada, reserva.RowVersion);

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _repository
//             .Setup(r => r.UpdateStatusAsync(
//                 codigo, request, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(actualizada);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.UpdateStatusAsync(codigo, request);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value.Estado, Is.EqualTo(Estado.Confirmada));
//         });

//         _vehiculoRepository.Verify(v => v.UpdateEstadoAsync(
//             "VEH001",
//             EstadoEnum.Reservado,
//             It.IsAny<CancellationToken>()), Times.Once);

//         _unitOfWork.Verify(
//             u => u.CommitTransactionAsync(), Times.Once);
//     }

//     [Test]
//     public async Task ConfirmarRecogidaAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.ConfirmarRecogidaAsync(codigo);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }

//     [Test]
//     public async Task ConfirmarRecogidaAsync_TransicionNoValida_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Finalizada;

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.ConfirmarRecogidaAsync(codigo);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task ConfirmarRecogidaAsync_ReservaConfirmada_DebeActualizarVehiculo()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Confirmada;
//         reserva.VehiculoId = "VEH001";
//         reserva.RowVersion = 1;

//         var actualizada = CrearReservaValida();
//         actualizada.Estado = Estado.EnCurso;
//         actualizada.VehiculoId = "VEH001";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _repository
//             .Setup(r => r.UpdateStatusAsync(
//                 codigo,
//                 It.IsAny<ReservaUpdateStatusRequestDto>(),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(actualizada);

//         // Evitamos que se envíe el email.
//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.ConfirmarRecogidaAsync(codigo);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value.Estado, Is.EqualTo(Estado.EnCurso));
//         });

//         _vehiculoRepository.Verify(v => v.BloquearVehiculoAsync(
//             "VEH001", It.IsAny<CancellationToken>()), Times.Once);

//         _vehiculoRepository.Verify(v => v.UpdateEstadoAsync(
//             "VEH001",
//             EstadoEnum.EnAlquiler,
//             It.IsAny<CancellationToken>()), Times.Once);

//         _unitOfWork.Verify(
//             u => u.CommitTransactionAsync(), Times.Once);
//     }

//     [Test]
//     public async Task ConfirmarDevolucionAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.ConfirmarDevolucionAsync(codigo);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }

//     [Test]
//     public async Task ConfirmarDevolucionAsync_TransicionNoValida_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Confirmada;

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.ConfirmarDevolucionAsync(codigo);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task ConfirmarDevolucionAsync_SinOtrasReservas_DebeLiberarVehiculo()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.EnCurso;
//         reserva.VehiculoId = "VEH001";

//         var actualizada = CrearReservaValida();
//         actualizada.Estado = Estado.Finalizada;
//         actualizada.VehiculoId = "VEH001";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _repository
//             .Setup(r => r.UpdateStatusAsync(
//                 codigo,
//                 It.IsAny<ReservaUpdateStatusRequestDto>(),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(actualizada);

//         _repository
//             .Setup(r => r.ExistsReservasActivasAsync(
//                 "VEH001", reserva.Id, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(false);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.ConfirmarDevolucionAsync(codigo);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value.Estado, Is.EqualTo(Estado.Finalizada));
//         });

//         _vehiculoRepository.Verify(v => v.UpdateEstadoAsync(
//             "VEH001",
//             EstadoEnum.Disponible,
//             It.IsAny<CancellationToken>()), Times.Once);

//         _unitOfWork.Verify(
//             u => u.CommitTransactionAsync(), Times.Once);
//     }

//     [Test]
//     public async Task ConfirmarDevolucionAsync_ConOtrasReservas_DebeMantenerVehiculoReservado()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.EnCurso;
//         reserva.VehiculoId = "VEH001";

//         var actualizada = CrearReservaValida();
//         actualizada.Estado = Estado.Finalizada;
//         actualizada.VehiculoId = "VEH001";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _repository
//             .Setup(r => r.UpdateStatusAsync(
//                 codigo,
//                 It.IsAny<ReservaUpdateStatusRequestDto>(),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(actualizada);

//         _repository
//             .Setup(r => r.ExistsReservasActivasAsync(
//                 "VEH001", reserva.Id, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(true);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.ConfirmarDevolucionAsync(codigo);

//         // Assert
//         Assert.That(result.IsSuccess, Is.True);

//         _vehiculoRepository.Verify(v => v.UpdateEstadoAsync(
//             "VEH001",
//             EstadoEnum.Reservado,
//             It.IsAny<CancellationToken>()), Times.Once);
//     }

//     [Test]
//     public async Task CancelarReservaAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.CancelarReservaAsync(codigo);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);
//     }

//     [Test]
//     public async Task CancelarReservaAsync_TransicionNoValida_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Finalizada;

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         // Act
//         var result = await _service.CancelarReservaAsync(codigo);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task CancelarReservaAsync_ReservaCancelable_DebeCancelarYDevolverPago()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.Estado = Estado.Confirmada;
//         reserva.VehiculoId = "VEH001";

//         var actualizada = CrearReservaValida();
//         actualizada.Estado = Estado.Cancelada;
//         actualizada.VehiculoId = "VEH001";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _repository
//             .Setup(r => r.UpdateStatusAsync(
//                 codigo,
//                 It.IsAny<ReservaUpdateStatusRequestDto>(),
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(actualizada);

//         _repository
//             .Setup(r => r.ExistsReservasActivasAsync(
//                 "VEH001", reserva.Id, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(false);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.CancelarReservaAsync(codigo);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value.Estado, Is.EqualTo(Estado.Cancelada));
//         });

//         _pagoRepository.Verify(p => p.DevolverPagoAsync(
//             reserva.Id, It.IsAny<CancellationToken>()), Times.Once);

//         _vehiculoRepository.Verify(v => v.UpdateEstadoAsync(
//             "VEH001",
//             EstadoEnum.Disponible,
//             It.IsAny<CancellationToken>()), Times.Once);

//         _unitOfWork.Verify(
//             u => u.CommitTransactionAsync(), Times.Once);
//     }

//     [Test]
//     public async Task UpdateVehicleAsync_ReservaNoExiste_DebeDevolverError()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var request = new ReservaUpdateVehicleRequestDto
//         (
//             "VEH002",
//             874
//         );

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.UpdateVehicleAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateVehicleAsync_VehiculoNoDisponible_DebeDevolverErrorYHacerRollback()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.VehiculoId = "VEH001";

//         var request = new ReservaUpdateVehicleRequestDto
//         (
//             "VEH002",
//             874
//         );

//         var error = NotFoundError.FromResource("Vehiculo", "VEH002");

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _disponibilidadService
//             .Setup(d => d.EstaDisponibleAsync(
//                 "VEH002",
//                 reserva.FechaRecogida,
//                 reserva.FechaDevolucion,
//                 reserva.Id,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Failure<Vehiculo, DomainError>(error));

//         // Act
//         var result = await _service.UpdateVehicleAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Once);

//         _repository.Verify(r => r.UpdateVehicleAsync(
//             codigo, request, It.IsAny<CancellationToken>()), Times.Never);
//     }

//     [Test]
//     public async Task UpdateVehicleAsync_VehiculoDisponible_DebeActualizarReserva()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         var reserva = CrearReservaValida();
//         reserva.VehiculoId = "VEH001";

//         var request = new ReservaUpdateVehicleRequestDto
//         (
//             "VEH002",
//             874
//         );

//         var vehiculo = new Vehiculo
//         {
//             Id = "VEH002"
//         };

//         var actualizada = CrearReservaValida();
//         actualizada.VehiculoId = "VEH002";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _disponibilidadService
//             .Setup(d => d.EstaDisponibleAsync(
//                 "VEH002",
//                 reserva.FechaRecogida,
//                 reserva.FechaDevolucion,
//                 reserva.Id,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Success<Vehiculo, DomainError>(vehiculo));

//         _repository
//             .Setup(r => r.UpdateVehicleAsync(
//                 codigo, request, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(actualizada);

//         // Evitamos el envío de email después del commit.
//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.UpdateVehicleAsync(codigo, request);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value.VehiculoId, Is.EqualTo("VEH002"));
//         });

//         _vehiculoRepository.Verify(v => v.BloquearVehiculoAsync(
//             "VEH002", It.IsAny<CancellationToken>()), Times.Once);

//         _repository.Verify(r => r.UpdateVehicleAsync(
//             codigo, request, It.IsAny<CancellationToken>()), Times.Once);

//         _unitOfWork.Verify(
//             u => u.CommitTransactionAsync(), Times.Once);
//     }

//      private static Oficina CrearOficinaValida()
//         {
//             return new Oficina
//             {
//                 Id = 1,
//                 Name = "Oficina central",
//                 Direccion = new Direccion
//                 {
//                     Calle = "Calle de prueba 10",
//                     CodigoPostal = "28001",
//                     Ciudad = "Madrid"
//                 },
//                 Telefono = "910000000",
//                 Localizacion = new Localizacion
//                 {
//                     Latitud = 40.4168m,
//                     Longitud = -3.7038m
//                 },
//                 Horario = "09:00-18:00",
//                 IdResponsable = 1,
//                 CreatedAt = DateTime.UtcNow,
//                 Activo = true
//             };
//         }

//     [Test]
//     public async Task UpdateFechasAsync_WhenUserDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         const string codigo = "ABC123";
//         var reserva = CrearReservaValida();
//         var cliente = CrearClienteValido();

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         var error = NotFoundError.FromResource("Usuario", cliente.IdUsuario.ToString());

//         _usuarioService
//             .Setup(s => s.GetByIdAsync(cliente.IdUsuario, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Failure<UsuarioDetalleDto, DomainError>(error));

//         var request = new ReservaUpdateFechaRequestDto(
//             new DateTime(2026, 12, 10, 10, 0, 0),
//             new DateTime(2026, 12, 12, 10, 0, 0),
//             reserva.RowVersion);

//         // Act
//         var result = await _service.UpdateFechasAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _repository.Verify(
//             r => r.GetOficinaById(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);
//     }
//     [Test]
//     public async Task UpdateFechasAsync_WhenOfficeDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         const string codigo = "ABC123";
//         var reserva = CrearReservaValida();
//         var cliente = CrearClienteValido();

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         // Configura aquí el Result.Success de UsuarioDto cuando tengamos su definición.

//         _repository
//             .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Oficina?)null);

//         // Act
//         // Este test necesita el setup de UsuarioDto para alcanzar la consulta de oficina.
//     }
//     [Test]
//     public async Task UpdateFechasAsync_WhenReservationDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         const string codigo = "ABC123";

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         var request = CrearRequestFechasValido();

//         // Act
//         var result = await _service.UpdateFechasAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _clienteRepository.Verify(
//             r => r.FindByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);
//     }
//     private static ReservaUpdateFechaRequestDto CrearRequestFechasValido()
//     {
//         return new ReservaUpdateFechaRequestDto(
//             FechaRecogida: new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc),
//             FechaDevolucion: new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc),
//             RowVersion: 1
//         );
//     }

//     [Test]
//     public async Task UpdateFechasAsync_WhenCustomerDoesNotExist_ReturnsFailure()
//     {
//         // Arrange
//         const string codigo = "ABC123";
//         var reserva = CrearReservaParaActualizarFechas();

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(
//             codigo, CrearRequestFechasValido());

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _usuarioService.Verify(
//             s => s.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);
//     }
//     [Test]
//     public async Task UpdateFechasAsync_ReservaNoExiste_ReturnsFailure()
//     {
//         // Arrange
//         var codigo = "ABC123";
//         var request = CrearRequestFechasValido();

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(codigo, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(codigo, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _clienteRepository.Verify(
//             r => r.FindByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_ClienteNoExiste_ReturnsFailure()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var request = CrearRequestFechasValido();

//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 reserva.CodigoRefencia!, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Cliente?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _usuarioService.Verify(
//             s => s.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_UsuarioNoExiste_ReturnsFailure()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();
//         var request = CrearRequestFechasValido();
//         var error = NotFoundError.FromResource("Usuario", "20");

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);

//         _usuarioService
//             .Setup(s => s.GetByIdAsync(cliente.IdUsuario, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Failure<UsuarioDetalleDto, DomainError>(error));

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _repository.Verify(
//             r => r.GetOficinaById(It.IsAny<long>(), It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_OficinaNoExiste_ReturnsFailure()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();
//         var request = CrearRequestFechasValido();

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);

//         _repository
//             .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Oficina?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_HorarioNoValido_ReturnsFailure()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();

//         var request = new ReservaUpdateFechaRequestDto(
//             FechaRecogida: new DateTime(2026, 12, 15, 22, 0, 0, DateTimeKind.Utc),
//             FechaDevolucion: new DateTime(2026, 12, 17, 22, 0, 0, DateTimeKind.Utc),
//             RowVersion: reserva.RowVersion
//         );

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);

//         _repository
//             .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(CrearOficinaValida());

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_VehiculoNoDisponible_ReturnsFailureAndRollback()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();
//         var request = CrearRequestFechasValido();
//         var error = NotFoundError.FromResource("Vehiculo", reserva.VehiculoId!);

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);
//         PrepararOficinaYDisponibilidad(reserva);

//         _disponibilidadService
//             .Setup(s => s.EstaDisponibleAsync(
//                 reserva.VehiculoId!,
//                 request.FechaRecogida,
//                 request.FechaDevolucion,
//                 reserva.Id,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Failure<Vehiculo, DomainError>(error));

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Once);

//         _repository.Verify(
//             r => r.UpdateFechasAsync(
//                 It.IsAny<string>(),
//                 It.IsAny<ReservaUpdateFechaRequestDto>(),
//                 It.IsAny<CancellationToken>()),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_RepositorioNoActualiza_ReturnsFailureAndRollback()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();
//         var request = CrearRequestFechasValido();

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);
//         PrepararOficinaYDisponibilidad(reserva);

//         _repository
//             .Setup(r => r.UpdateFechasAsync(
//                 reserva.CodigoRefencia!,
//                 request,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync((Reserva?)null);

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.That(result.IsFailure, Is.True);

//         _unitOfWork.Verify(
//             u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Once);

//         _unitOfWork.Verify(
//             u => u.CommitTransactionAsync(),
//             Times.Never);
//     }

//     [Test]
//     public async Task UpdateFechasAsync_DatosCorrectos_ActualizaReservaYEnviaEmail()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();
//         var request = CrearRequestFechasValido();

//         var reservaActualizada = CrearReservaParaActualizarFechas();
//         reservaActualizada.FechaRecogida = request.FechaRecogida;
//         reservaActualizada.FechaDevolucion = request.FechaDevolucion;

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);
//         PrepararOficinaYDisponibilidad(reserva);

//         _repository
//             .Setup(r => r.UpdateFechasAsync(
//                 reserva.CodigoRefencia!,
//                 request,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reservaActualizada);

//         // Act
//         var result = await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request);

//         // Assert
//         Assert.Multiple(() =>
//         {
//             Assert.That(result.IsSuccess, Is.True);
//             Assert.That(result.Value.FechaRecogida, Is.EqualTo(request.FechaRecogida));
//             Assert.That(result.Value.FechaDevolucion, Is.EqualTo(request.FechaDevolucion));
//         });

//         _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
//         _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
//         _unitOfWork.Verify(u => u.CommitTransactionAsync(), Times.Once);
//         _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);

//         _notificationEmailService.Verify(
//             n => n.EnviarAsync(
//                 It.IsAny<ReservaUpdatedNotificationDto>(),
//                 It.IsAny<CancellationToken>()),
//             Times.Once);
//     }

//     [Test]
//     public void UpdateFechasAsync_SeProduceExcepcion_LanzaExcepcionYHaceRollback()
//     {
//         // Arrange
//         var reserva = CrearReservaParaActualizarFechas();
//         var cliente = CrearClienteValido();
//         var request = CrearRequestFechasValido();

//         PrepararDatosPreviosUpdateFechas(reserva, cliente);
//         PrepararOficinaYDisponibilidad(reserva);

//         _repository
//             .Setup(r => r.UpdateFechasAsync(
//                 reserva.CodigoRefencia!,
//                 request,
//                 It.IsAny<CancellationToken>()))
//             .ThrowsAsync(new Exception("Error de prueba"));

//         // Act & Assert
//         Assert.ThrowsAsync<Exception>(async () =>
//             await _service.UpdateFechasAsync(reserva.CodigoRefencia!, request));

//         _unitOfWork.Verify(
//             u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()),
//             Times.Once);
//     }
//     private static ReservaUpdateFechaRequestDto CrearRequestFechasValido()
//     {
//         return new ReservaUpdateFechaRequestDto(
//             FechaRecogida: new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc),
//             FechaDevolucion: new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc),
//             RowVersion: 1
//         );
//     }

//     private static Reserva CrearReservaParaActualizarFechas()
//     {
//         return new Reserva
//         {
//             Id = 1,
//             CodigoRefencia = "ABC123",
//             ClienteId = 10,
//             VehiculoId = "VEH001",
//             FechaRecogida = new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc),
//             FechaDevolucion = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc),
//             RowVersion = 1
//         };
//     }




   

//     private void PrepararDatosPreviosUpdateFechas(Reserva reserva, Cliente cliente)
//     {
//         _repository
//             .Setup(r => r.GetReservaByCodigoReferenciaAsync(
//                 reserva.CodigoRefencia!, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(reserva);

//         _clienteRepository
//             .Setup(r => r.FindByIdAsync(
//                 reserva.ClienteId, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(cliente);

//         _usuarioService
//             .Setup(s => s.GetByIdAsync(
//                 cliente.IdUsuario, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Success<UsuarioDetalleDto, DomainError>(null!));
//     }

//     private void PrepararOficinaYDisponibilidad(Reserva reserva)
//     {
//         _repository
//             .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
//             .ReturnsAsync(CrearOficinaValida());

//         _disponibilidadService
//             .Setup(s => s.EstaDisponibleAsync(
//                 reserva.VehiculoId!,
//                 It.IsAny<DateTime>(),
//                 It.IsAny<DateTime>(),
//                 reserva.Id,
//                 It.IsAny<CancellationToken>()))
//             .ReturnsAsync(Result.Success<Vehiculo, DomainError>(
//                 new Vehiculo
//                 {
//                     Id = reserva.VehiculoId!
//                 }));
//     }
    
// }