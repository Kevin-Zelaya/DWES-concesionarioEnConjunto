using System.Net;
using APIAlquilerVehiculos.Dtos.Email;
using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Dtos.Usuarios;
using APIAlquilerVehiculos.Entities.Cassandra;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Repositories.Clientes;
using APIAlquilerVehiculos.Repositories.Vehiculos;
using APIAlquilerVehiculos.Services.Cassandra;
using APIAlquilerVehiculos.Services.Email;
using APIAlquilerVehiculos.Services.Pagos;
using APIAlquilerVehiculos.Services.Reservas;
using APIAlquilerVehiculos.Services.Usuarios;
using APIAlquilerVehiculos.storage;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using Moq;

namespace APIAlquilerVehiculos.Test.Services.Test.Reservas;

/// <summary>
/// Tests de <see cref="ReservaService"/> que completan los de <c>ReservaServiceTests</c>.
/// Cubren la creación de reservas (todas sus validaciones y el cálculo de líneas), la descarga de facturas,
/// los bloques catch (rollback + relanzar la excepción) y las ramas de notificación por correo.
/// </summary>
/// <remarks>
/// Todas las dependencias son mocks salvo <see cref="IncidenciaService"/>, que es una clase en memoria.
/// </remarks>
[TestFixture]
public class ReservaServiceCoberturaTests
{
    private Mock<IReservaRepository> _repository = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<ILineaReservaService> _lineaService = null!;
    private Mock<ILineaReservaFactory> _lineaFactory = null!;
    private Mock<IDisponibilidadService> _disponibilidad = null!;
    private Mock<IVehiculosRepository> _vehiculoRepository = null!;
    private Mock<IClienteRepository> _clienteRepository = null!;
    private Mock<IRecargoRepository> _recargoRepository = null!;
    private Mock<INotificationService> _notificationService = null!;
    private Mock<IReservaEventoService> _eventoService = null!;
    private Mock<INotificationEmailService> _emailService = null!;
    private Mock<IUsuarioService> _usuarioService = null!;
    private Mock<IPagoService> _pagoService = null!;
    private Mock<IFacturaService> _facturaService = null!;
    private Mock<IStorageService> _storageService = null!;
    private ReservaService _service = null!;

    // Fechas de una reserva válida: lunes 11 y miércoles 13 de enero de 2027 a las 12:00 (dentro del horario)
    private static readonly DateTime Recogida = new(2027, 1, 11, 12, 0, 0);
    private static readonly DateTime Devolucion = new(2027, 1, 13, 12, 0, 0);

    private const long UsuarioId = 20;
    private const long ClienteId = 50;

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<IReservaRepository>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _lineaService = new Mock<ILineaReservaService>();
        _lineaFactory = new Mock<ILineaReservaFactory>();
        _disponibilidad = new Mock<IDisponibilidadService>();
        _vehiculoRepository = new Mock<IVehiculosRepository>();
        _clienteRepository = new Mock<IClienteRepository>();
        _recargoRepository = new Mock<IRecargoRepository>();
        _notificationService = new Mock<INotificationService>();
        _eventoService = new Mock<IReservaEventoService>();
        _emailService = new Mock<INotificationEmailService>();
        _usuarioService = new Mock<IUsuarioService>();
        _pagoService = new Mock<IPagoService>();
        _facturaService = new Mock<IFacturaService>();
        _storageService = new Mock<IStorageService>();

        _service = new ReservaService(
            _repository.Object,
            new Mock<ILogger<ReservaService>>().Object,
            _unitOfWork.Object,
            _lineaService.Object,
            _lineaFactory.Object,
            _disponibilidad.Object,
            _vehiculoRepository.Object,
            _clienteRepository.Object,
            new IncidenciaService(),
            _recargoRepository.Object,
            _notificationService.Object,
            _eventoService.Object,
            _emailService.Object,
            _usuarioService.Object,
            _pagoService.Object,
            _facturaService.Object,
            _storageService.Object);
    }

    // =========================================================
    // CreateReservaAsync
    // =========================================================

    [Test]
    public async Task CreateReservaAsync_WhenClienteDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        _clienteRepository
            .Setup(r => r.FindByUserId(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.CreateReservaAsync(CrearRequest(), 1);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
        _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateReservaAsync_WhenOficinaDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        ConfigurarClienteParaCrear(edad: 30);
        _repository
            .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Oficina?)null);

        // Act
        var result = await _service.CreateReservaAsync(CrearRequest(), 1);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Message, Does.Contain("Oficina"));
    }

    [Test]
    public async Task CreateReservaAsync_WhenDatesOutsideSchedule_ReturnsHorarioNoValido()
    {
        // Arrange: el sábado 16 de enero de 2027 la oficina está cerrada
        ConfigurarClienteParaCrear(edad: 30);
        ConfigurarOficina();
        var request = CrearRequest() with { FechaRecogida = new DateTime(2027, 1, 16, 12, 0, 0) };

        // Act
        var result = await _service.CreateReservaAsync(request, 1);

        // Assert
        Assert.That(result.IsFailure, Is.True);
        _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateReservaAsync_WhenVehiculoNotAvailable_RollsBack()
    {
        // Arrange
        ConfigurarClienteParaCrear(edad: 30);
        ConfigurarOficina();
        var error = new DomainError("Vehículo no disponible", HttpStatusCode.Conflict);
        _disponibilidad
            .Setup(d => d.EstaDisponibleAsync("vehiculo01", It.IsAny<DateTime>(), It.IsAny<DateTime>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<Vehiculo, DomainError>(error));

        // Act
        var result = await _service.CreateReservaAsync(CrearRequest(), 1);

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateReservaAsync_WhenLineaFactoryFails_RollsBack()
    {
        // Arrange: la línea de tipo Extra no se puede crear (por ejemplo, el extra no existe)
        ConfigurarCreacionHastaDisponibilidad(edad: 30);
        var error = NotFoundError.FromResource("Extra", "9");
        _lineaFactory
            .Setup(f => f.CreateAsync(It.Is<LineaReservaCreateRequestDto>(l => l.Tipo == TipoLinea.Extra), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<LineaReserva, DomainError>(error));

        var request = CrearRequest([new LineaReservaCreateRequestDto(TipoLinea.Extra, 9, 1)]);

        // Act
        var result = await _service.CreateReservaAsync(request, 1);

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.CreateAsync(It.IsAny<Reserva>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateReservaAsync_WhenCreateLineasFails_RollsBack()
    {
        // Arrange
        ConfigurarCreacionHastaDisponibilidad(edad: 30);
        ConfigurarCreateRepositorio();
        var error = new DomainError("Error al guardar líneas", HttpStatusCode.BadRequest);
        _lineaService
            .Setup(l => l.CreateLineasReservaAsync(It.IsAny<List<LineaReserva>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<List<LineaReserva>, DomainError>(error));

        // Act
        var result = await _service.CreateReservaAsync(CrearRequest(), 1);

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CreateReservaAsync_WhenPagoFails_RollsBack()
    {
        // Arrange
        ConfigurarCreacionHastaDisponibilidad(edad: 30);
        ConfigurarCreateRepositorio();
        ConfigurarCreateLineasOk();
        var error = new BusinessRuleError("Importe inválido");
        _pagoService
            .Setup(p => p.CrearPagoAsync(77, It.IsAny<decimal>(), TipoOperacionPago.PagoInicial, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<PagoResponseDto, DomainError>(error));

        // Act
        var result = await _service.CreateReservaAsync(CrearRequest(), 1);

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task CreateReservaAsync_WhenAllOk_CreatesReservaAndNotifies()
    {
        // Arrange: cliente adulto, con una póliza diaria, un extra de precio único
        // y líneas de Vehiculo / Recargo joven en la petición, que el servicio debe ignorar (las genera él)
        var vehiculo = ConfigurarCreacionHastaDisponibilidad(edad: 30);
        ConfigurarCreateRepositorio();
        ConfigurarCreateLineasOk();
        ConfigurarPagoInicialOk();
        ConfigurarNotificacion();

        _lineaFactory
            .Setup(f => f.CreateAsync(It.Is<LineaReservaCreateRequestDto>(l => l.Tipo == TipoLinea.Poliza), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<LineaReserva, DomainError>(
                new LineaReserva { Tipo = TipoLinea.Poliza, Concepto = "Todo riesgo", Cantidad = 1, PrecioUnitario = 10m, TipoPrecio = TipoPrecio.Diario }));
        _lineaFactory
            .Setup(f => f.CreateAsync(It.Is<LineaReservaCreateRequestDto>(l => l.Tipo == TipoLinea.Extra), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<LineaReserva, DomainError>(
                new LineaReserva { Tipo = TipoLinea.Extra, Concepto = "GPS", Cantidad = 1, PrecioUnitario = 5m, TipoPrecio = TipoPrecio.Unico }));

        List<LineaReserva>? lineasGuardadas = null;
        _lineaService
            .Setup(l => l.CreateLineasReservaAsync(It.IsAny<List<LineaReserva>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback((List<LineaReserva> lineas, int _, CancellationToken _) => lineasGuardadas = lineas)
            .ReturnsAsync((List<LineaReserva> lineas, int _, CancellationToken _) => Result.Success<List<LineaReserva>, DomainError>(lineas));

        var request = CrearRequest(
        [
            new LineaReservaCreateRequestDto(TipoLinea.Vehiculo, 0, 1),
            new LineaReservaCreateRequestDto(TipoLinea.Recargo, 1, 1),
            new LineaReservaCreateRequestDto(TipoLinea.Poliza, 2, 1),
            new LineaReservaCreateRequestDto(TipoLinea.Extra, 3, 1)
        ]);

        // Act
        var result = await _service.CreateReservaAsync(request, 1);

        // Assert
        Assert.That(result.IsSuccess, Is.True, () => result.Error.Message);
        Assert.Multiple(() =>
        {
            // Línea de vehículo (generada) + póliza + extra. Sin recargo joven porque el cliente tiene 30 años
            Assert.That(lineasGuardadas!.Select(l => l.Tipo),
                Is.EqualTo(new[] { TipoLinea.Vehiculo, TipoLinea.Poliza, TipoLinea.Extra }));
            // La póliza es diaria: su cantidad pasa a ser el número de días (2)
            Assert.That(lineasGuardadas!.Single(l => l.Tipo == TipoLinea.Poliza).Cantidad, Is.EqualTo(2));
            Assert.That(lineasGuardadas!.Single(l => l.Tipo == TipoLinea.Extra).Cantidad, Is.EqualTo(1));
            Assert.That(vehiculo.Estado, Is.EqualTo(EstadoEnum.Reservado));
            Assert.That(result.Value.PrecioTotal, Is.EqualTo(200m));
        });

        _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _eventoService.Verify(e => e.RegistrarEventoAsync(
            It.Is<ReservaEvento>(ev => ev.TipoEvento == "ReservaCreada" && ev.Polizas.SequenceEqual(new[] { "Todo riesgo" }))), Times.Once);
        _storageService.Verify(s => s.SaveBytesAsync(It.IsAny<byte[]>(), "RES077.pdf", "facturas"), Times.Once);
        _emailService.Verify(e => e.EnviarAsync(
                It.Is<ReservaEstadoNotificationDto>(d => d.Titulo == "Reserva Pendiente de Pago"),
                It.IsAny<CancellationToken>(), It.IsAny<byte[]?>(), "RES077"),
            Times.Once);
        _notificationService.Verify(n => n.NotifyUserAsync(UsuarioId.ToString(), It.IsAny<ResourceNotification<string>>()), Times.Once);
    }

    // Cliente menor de 25 años → se añade la línea de recargo por conductor joven.
    // Con recargo configurado en BD se usa su porcentaje (10 % de 40 € = 4 €); sin él, un 25 % fijo (10 €).
    [TestCase(true, 4)]
    [TestCase(false, 10)]
    public async Task CreateReservaAsync_WhenClienteIsYoung_AddsRecargoJoven(bool hayRecargo, decimal precioEsperado)
    {
        // Arrange
        ConfigurarCreacionHastaDisponibilidad(edad: 20);
        ConfigurarCreateRepositorio();
        ConfigurarPagoInicialOk();
        ConfigurarNotificacion();

        _recargoRepository
            .Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(hayRecargo
                ? new Recargo { Id = 1, Nombre = "Conductor joven", Importe = 10m, TipoPrecio = TipoPrecio.Diario }
                : null);

        List<LineaReserva>? lineasGuardadas = null;
        _lineaService
            .Setup(l => l.CreateLineasReservaAsync(It.IsAny<List<LineaReserva>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Callback((List<LineaReserva> lineas, int _, CancellationToken _) => lineasGuardadas = lineas)
            .ReturnsAsync((List<LineaReserva> lineas, int _, CancellationToken _) => Result.Success<List<LineaReserva>, DomainError>(lineas));

        // Act
        var result = await _service.CreateReservaAsync(CrearRequest(), 1);

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        var recargo = lineasGuardadas!.Single(l => l.Tipo == TipoLinea.Recargo);
        Assert.That(recargo.PrecioUnitario, Is.EqualTo(precioEsperado));
    }

    [Test]
    public void CreateReservaAsync_WhenUnexpectedException_RollsBackAndRethrows()
    {
        // Arrange: falla el bloqueo del vehículo dentro de la transacción
        ConfigurarClienteParaCrear(edad: 30);
        ConfigurarOficina();
        _vehiculoRepository
            .Setup(v => v.BloquearVehiculoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("Bloqueo"));

        // Act + Assert
        Assert.ThrowsAsync<TimeoutException>(async () => await _service.CreateReservaAsync(CrearRequest(), 1));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // =========================================================
    // GetFacturaByCodigo
    // =========================================================

    [Test]
    public async Task GetFacturaByCodigo_WhenClienteDoesNotExist_ReturnsFailure()
    {
        // Act
        var result = await _service.GetFacturaByCodigo(UsuarioId, "RES001");

        // Assert
        Assert.That(result.IsFailure, Is.True);
    }

    [Test]
    public async Task GetFacturaByCodigo_WhenReservaDoesNotExist_ReturnsFailure()
    {
        // Arrange
        ConfigurarClientePorUsuario();

        // Act
        var result = await _service.GetFacturaByCodigo(UsuarioId, "RES001");

        // Assert
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task GetFacturaByCodigo_WhenReservaBelongsToAnotherCliente_ReturnsForbidden()
    {
        // Arrange
        ConfigurarClientePorUsuario();
        var reserva = CrearReserva(Estado.Confirmada);
        reserva.ClienteId = 999;
        ConfigurarReservaPorCodigo(reserva);

        // Act
        var result = await _service.GetFacturaByCodigo(UsuarioId, reserva.CodigoRefencia!);

        // Assert
        Assert.That(result.Error, Is.InstanceOf<ForbiddenError>());
    }

    [Test]
    public async Task GetFacturaByCodigo_WhenFileCannotBeRead_ReturnsStorageError()
    {
        // Arrange
        ConfigurarClientePorUsuario();
        var reserva = CrearReserva(Estado.Confirmada);
        ConfigurarReservaPorCodigo(reserva);

        var error = new DomainError("Fichero no encontrado", HttpStatusCode.NotFound);
        _storageService
            .Setup(s => s.ReadBytesAsync("RES001.pdf", "facturas"))
            .ReturnsAsync(Result.Failure<byte[], DomainError>(error));

        // Act
        var result = await _service.GetFacturaByCodigo(UsuarioId, "RES001");

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
    }

    [Test]
    public async Task GetFacturaByCodigo_WhenEverythingIsOk_ReturnsPdfBytes()
    {
        // Arrange
        ConfigurarClientePorUsuario();
        ConfigurarReservaPorCodigo(CrearReserva(Estado.Confirmada));

        _storageService
            .Setup(s => s.ReadBytesAsync("RES001.pdf", "facturas"))
            .ReturnsAsync(Result.Success<byte[], DomainError>([1, 2, 3]));

        // Act
        var result = await _service.GetFacturaByCodigo(UsuarioId, "RES001");

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new byte[] { 1, 2, 3 }));
    }

    // =========================================================
    // UpdateFechasAsync / CrearPagoAsync (privado)
    // =========================================================

    // Solo se pueden cambiar las fechas de reservas Pendientes o Confirmadas
    [TestCase(Estado.EnCurso)]
    [TestCase(Estado.Cancelada)]
    public async Task UpdateFechasAsync_WhenEstadoDoesNotAllowChanges_ReturnsError(Estado estado)
    {
        // Arrange
        ConfigurarReservaPorCodigo(CrearReserva(estado));

        // Act
        var result = await _service.UpdateFechasAsync("RES001", new ReservaUpdateFechaRequestDto(Recogida, Devolucion, 1));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task UpdateFechasAsync_WhenConfirmadaAndPagoAdicionalFails_RollsBack()
    {
        // Arrange: reserva confirmada de 100 €; al alargarla, el total pasa a 150 € → pago adicional de 50 €
        var reserva = CrearReserva(Estado.Confirmada);
        reserva.PrecioTotal = 100m;
        ConfigurarReservaPorCodigo(reserva);
        ConfigurarNotificacion();
        ConfigurarOficina();

        var request = new ReservaUpdateFechaRequestDto(Recogida, Devolucion, 1);
        _disponibilidad
            .Setup(d => d.EstaDisponibleAsync(reserva.VehiculoId!, Recogida, Devolucion, reserva.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<Vehiculo, DomainError>(CrearVehiculo()));
        _repository
            .Setup(r => r.UpdateFechasAsync("RES001", request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearReserva(Estado.Confirmada));
        _lineaService
            .Setup(l => l.CalculateTotalByLineas(It.IsAny<List<LineaReserva>>()))
            .Returns(150m);

        var error = new BusinessRuleError("Pago rechazado");
        _pagoService
            .Setup(p => p.CrearPagoAsync(reserva.Id, 50m, TipoOperacionPago.PagoAdicional, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<PagoResponseDto, DomainError>(error));

        // Act
        var result = await _service.UpdateFechasAsync("RES001", request);

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // =========================================================
    // UpdateStatusAsync (rama del switch de estados del vehículo)
    // =========================================================

    [Test]
    public async Task UpdateStatusAsync_WhenFinalizada_SetsVehiculoDisponible()
    {
        // Arrange: EnCurso → Finalizada libera el vehículo (no hay más reservas activas)
        var reserva = CrearReserva(Estado.EnCurso);
        ConfigurarUpdateStatus(reserva, Estado.Finalizada);
        ConfigurarNotificacion();

        // Act
        var result = await _service.UpdateStatusAsync(reserva.Id, new ReservaUpdateStatusRequestDto(Estado.Finalizada, 1));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _vehiculoRepository.Verify(v => v.UpdateEstado("vehiculo01", EstadoEnum.Disponible, It.IsAny<CancellationToken>()), Times.Once);
        _emailService.Verify(e => e.EnviarAsync(
            It.Is<ReservaEstadoNotificationDto>(d => d.Titulo == "Reserva Finalizada"),
            It.IsAny<CancellationToken>(), null, null), Times.Once);
    }

    [Test]
    public async Task UpdateStatusAsync_WhenConfirmada_ReservesVehiculoAndSendsConfirmationEmail()
    {
        // Arrange
        var reserva = CrearReserva(Estado.Pendiente);
        ConfigurarUpdateStatus(reserva, Estado.Confirmada);
        ConfigurarNotificacion();

        // Act
        var result = await _service.UpdateStatusAsync(reserva.Id, new ReservaUpdateStatusRequestDto(Estado.Confirmada, 1));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _vehiculoRepository.Verify(v => v.UpdateEstado("vehiculo01", EstadoEnum.Reservado, It.IsAny<CancellationToken>()), Times.Once);
        _emailService.Verify(e => e.EnviarAsync(
            It.Is<ReservaEstadoNotificationDto>(d => d.TipoAviso == TipoAvisoEmail.Exito),
            It.IsAny<CancellationToken>(), null, null), Times.Once);
    }

    [Test]
    public async Task UpdateStatusAsync_WhenCaducada_DoesNotChangeVehiculo()
    {
        // Arrange: Pendiente → Caducada no tiene estado de vehículo asociado (rama "_ => null" del switch)
        var reserva = CrearReserva(Estado.Pendiente);
        ConfigurarUpdateStatus(reserva, Estado.Caducada);
        ConfigurarNotificacion();

        // Act
        var result = await _service.UpdateStatusAsync(reserva.Id, new ReservaUpdateStatusRequestDto(Estado.Caducada, 1));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _vehiculoRepository.Verify(v => v.UpdateEstado(It.IsAny<string>(), It.IsAny<EstadoEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_WhenClienteNotFoundForEmail_StillSucceeds()
    {
        // Arrange: no se encuentra el cliente para el correo → se registra un aviso y no se envía nada
        var reserva = CrearReserva(Estado.Pendiente);
        ConfigurarUpdateStatus(reserva, Estado.Caducada);
        _clienteRepository
            .Setup(c => c.FindByIdAsync(ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.UpdateStatusAsync(reserva.Id, new ReservaUpdateStatusRequestDto(Estado.Caducada, 1));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _emailService.Verify(e => e.EnviarAsync(It.IsAny<IEmailNotificacionDto>(), It.IsAny<CancellationToken>(), It.IsAny<byte[]?>(), It.IsAny<string?>()), Times.Never);
    }

    [Test]
    public async Task UpdateStatusAsync_WhenUsuarioNotFoundForEmail_StillSucceeds()
    {
        // Arrange: existe el cliente pero no su usuario (no hay email al que escribir)
        var reserva = CrearReserva(Estado.Pendiente);
        ConfigurarUpdateStatus(reserva, Estado.Caducada);
        _clienteRepository
            .Setup(c => c.FindByIdAsync(ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente(30));
        _usuarioService
            .Setup(u => u.GetByIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<UsuarioDetalleDto, DomainError>(NotFoundError.FromResource("Usuario", "20")));

        // Act
        var result = await _service.UpdateStatusAsync(reserva.Id, new ReservaUpdateStatusRequestDto(Estado.Caducada, 1));

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _emailService.Verify(e => e.EnviarAsync(It.IsAny<IEmailNotificacionDto>(), It.IsAny<CancellationToken>(), It.IsAny<byte[]?>(), It.IsAny<string?>()), Times.Never);
    }

    // =========================================================
    // ConfirmarRecogida / ConfirmarDevolucion / Cancelar: catch y pólizas
    // =========================================================

    [Test]
    public void ConfirmarRecogidaAsync_WhenUnexpectedException_RollsBackAndRethrows()
    {
        // Arrange
        ConfigurarReservaPorCodigo(CrearReserva(Estado.Confirmada));
        ConfigurarBloqueoFalla();

        // Act + Assert
        Assert.ThrowsAsync<TimeoutException>(async () => await _service.ConfirmarRecogidaAsync("RES001"));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task ConfirmarDevolucionAsync_WithPoliza_RegistersEventWithPolizas()
    {
        // Arrange: reserva en curso con una póliza → el evento de Cassandra incluye su nombre
        var reserva = CrearReserva(Estado.EnCurso);
        reserva.Lineas = [new LineaReserva { Tipo = TipoLinea.Poliza, Concepto = "Básica" }];
        ConfigurarReservaPorCodigo(reserva);
        ConfigurarNotificacion();
        _repository
            .Setup(r => r.UpdateStatusAsync("RES001", It.IsAny<ReservaUpdateStatusRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearReserva(Estado.Finalizada));

        // Act
        var result = await _service.ConfirmarDevolucionAsync("RES001");

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _eventoService.Verify(e => e.RegistrarEventoAsync(
            It.Is<ReservaEvento>(ev => ev.TipoEvento == "VehiculoDevuelto" && ev.Polizas.Contains("Básica"))), Times.Once);
    }

    [Test]
    public void ConfirmarDevolucionAsync_WhenUnexpectedException_RollsBackAndRethrows()
    {
        // Arrange
        ConfigurarReservaPorCodigo(CrearReserva(Estado.EnCurso));
        ConfigurarBloqueoFalla();

        // Act + Assert
        Assert.ThrowsAsync<TimeoutException>(async () => await _service.ConfirmarDevolucionAsync("RES001"));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task CancelarReservaAsync_WithPoliza_RegistersEventWithPolizas()
    {
        // Arrange
        var reserva = CrearReserva(Estado.Confirmada);
        reserva.Lineas = [new LineaReserva { Tipo = TipoLinea.Poliza, Concepto = "Todo riesgo" }];
        ConfigurarReservaPorCodigo(reserva);
        ConfigurarNotificacion();
        _repository
            .Setup(r => r.UpdateStatusAsync("RES001", It.IsAny<ReservaUpdateStatusRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearReserva(Estado.Cancelada));
        _pagoService
            .Setup(p => p.CrearPagoAsync(reserva.Id, reserva.PrecioTotal, TipoOperacionPago.DevolucionTotal, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<PagoResponseDto, DomainError>(new PagoResponseDto()));

        // Act
        var result = await _service.CancelarReservaAsync("RES001");

        // Assert
        Assert.That(result.IsSuccess, Is.True);
        _eventoService.Verify(e => e.RegistrarEventoAsync(
            It.Is<ReservaEvento>(ev => ev.TipoEvento == "ReservaCancelada" && ev.Polizas.Contains("Todo riesgo"))), Times.Once);
    }

    [Test]
    public void CancelarReservaAsync_WhenUnexpectedException_RollsBackAndRethrows()
    {
        // Arrange
        ConfigurarReservaPorCodigo(CrearReserva(Estado.Confirmada));
        ConfigurarBloqueoFalla();

        // Act + Assert
        Assert.ThrowsAsync<TimeoutException>(async () => await _service.CancelarReservaAsync("RES001"));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // =========================================================
    // UpdateVehicleAsync
    // =========================================================

    [TestCase(Estado.EnCurso)]
    [TestCase(Estado.Finalizada)]
    public async Task UpdateVehicleAsync_WhenEstadoDoesNotAllowChanges_ReturnsError(Estado estado)
    {
        // Arrange
        ConfigurarReservaPorCodigo(CrearReserva(estado));

        // Act
        var result = await _service.UpdateVehicleAsync("RES001", new ReservaUpdateVehicleRequestDto("vehiculo02", 1));

        // Assert
        Assert.That(result.IsFailure, Is.True);
        _unitOfWork.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task UpdateVehicleAsync_WhenClienteNotFoundAfterCommit_ReturnsNotFound()
    {
        // Arrange: todo el cambio va bien, pero al final no se encuentra el cliente para avisarle
        ConfigurarUpdateVehicleOk();
        _clienteRepository
            .Setup(c => c.FindByIdAsync(ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        // Act
        var result = await _service.UpdateVehicleAsync("RES001", new ReservaUpdateVehicleRequestDto("vehiculo02", 1));

        // Assert: la transacción ya se confirmó, pero el método devuelve el error del cliente
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.InstanceOf<NotFoundError>());
        _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task UpdateVehicleAsync_WhenUsuarioNotFoundAfterCommit_ReturnsError()
    {
        // Arrange
        ConfigurarUpdateVehicleOk();
        _clienteRepository
            .Setup(c => c.FindByIdAsync(ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente(30));
        var error = NotFoundError.FromResource("Usuario", "20");
        _usuarioService
            .Setup(u => u.GetByIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<UsuarioDetalleDto, DomainError>(error));

        // Act
        var result = await _service.UpdateVehicleAsync("RES001", new ReservaUpdateVehicleRequestDto("vehiculo02", 1));

        // Assert
        Assert.That(result.Error, Is.EqualTo(error));
    }

    [Test]
    public void UpdateVehicleAsync_WhenUnexpectedException_RollsBackAndRethrows()
    {
        // Arrange
        ConfigurarReservaPorCodigo(CrearReserva(Estado.Confirmada));
        ConfigurarBloqueoFalla();

        // Act + Assert
        Assert.ThrowsAsync<TimeoutException>(async () =>
            await _service.UpdateVehicleAsync("RES001", new ReservaUpdateVehicleRequestDto("vehiculo02", 1)));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // =========================================================
    // ProcesarReservasPendientesAsync (no presentados)
    // =========================================================

    // Si el vehículo estaba "Reservado" se recalcula su estado:
    //  - sin otras reservas activas → pasa a Disponible
    //  - con otras reservas activas → sigue Reservado (Reservado → Reservado no es transición válida, no se actualiza)
    [TestCase(false, 1)]
    [TestCase(true, 0)]
    public async Task ProcesarReservasPendientesAsync_WhenVehiculoReservado_RecalculatesVehiculoEstado(
        bool hayOtrasReservas, int vecesActualizado)
    {
        // Arrange
        var reserva = ConfigurarNoPresentado(EstadoEnum.Reservado);
        _repository
            .Setup(r => r.ExistsReservasActivasAsync("vehiculo01", reserva.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(hayOtrasReservas);
        _pagoService
            .Setup(p => p.CrearPagoAsync(reserva.Id, It.IsAny<decimal>(), TipoOperacionPago.PagoAdicional, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<PagoResponseDto, DomainError>(new PagoResponseDto()));

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        Assert.That(reserva.Estado, Is.EqualTo(Estado.NoPresentado));
        _vehiculoRepository.Verify(v => v.UpdateEstado("vehiculo01", EstadoEnum.Disponible, It.IsAny<CancellationToken>()),
            Times.Exactly(vecesActualizado));
        _emailService.Verify(e => e.EnviarAsync(
            It.Is<ReservaEstadoNotificationDto>(d => d.Titulo == "Reserva No Presentada"),
            It.IsAny<CancellationToken>(), null, null), Times.Once);
    }

    [Test]
    public async Task ProcesarReservasPendientesAsync_WhenPagoFails_RollsBackAndContinues()
    {
        // Arrange
        var reserva = ConfigurarNoPresentado(EstadoEnum.EnAlquiler);
        _pagoService
            .Setup(p => p.CrearPagoAsync(reserva.Id, It.IsAny<decimal>(), TipoOperacionPago.PagoAdicional, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<PagoResponseDto, DomainError>(new BusinessRuleError("error")));

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task ProcesarReservasPendientesAsync_WhenExceptionInOneReserva_RollsBackAndDoesNotThrow()
    {
        // Arrange: el proceso automático nunca debe romperse por una reserva concreta
        ConfigurarNoPresentado(EstadoEnum.EnAlquiler);
        ConfigurarBloqueoFalla();

        // Act
        await _service.ProcesarReservasPendientesAsync();

        // Assert
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // =========================================================
    // Helpers
    // =========================================================

    private static ReservaCreateRequestDto CrearRequest(List<LineaReservaCreateRequestDto>? lineas = null) =>
        new(UsuarioId, CategoriaEnum.Coupe, "vehiculo01", Recogida, Devolucion, lineas ?? []);

    private static Cliente CrearCliente(int edad) => new()
    {
        Id = ClienteId,
        IdUsuario = UsuarioId,
        Nombre = "Juan",
        Apellidos = "Pérez",
        Usuario = new Usuario(),
        FechaNacimiento = DateTime.Today.AddYears(-edad).AddDays(-1),
        IsActivo = true,
        CreatedAt = DateTime.UtcNow
    };

    private static Vehiculo CrearVehiculo() => new()
    {
        Id = "vehiculo01",
        Matricula = "1234ABC",
        Modelo = "Ibiza",
        categoria = CategoriaEnum.Coupe,
        precioPorDia = 40m,
        Estado = EstadoEnum.Disponible,
        Marca = new Marca { Nombre = "Seat" }
    };

    private static Reserva CrearReserva(Estado estado) => new()
    {
        Id = 10,
        CodigoRefencia = "RES001",
        ClienteId = ClienteId,
        VehiculoId = "vehiculo01",
        FechaCreacion = DateTime.UtcNow,
        FechaRecogida = Recogida.ToUniversalTime(),
        FechaDevolucion = Devolucion.ToUniversalTime(),
        Estado = estado,
        PrecioTotal = 80m,
        RowVersion = 1
    };

    private static UsuarioDetalleDto CrearUsuario() => new(
        Id: UsuarioId,
        Email: "juan@test.local",
        NombreYApellidos: "Juan Pérez",
        Telefono: "600000000",
        Rol: "Cliente",
        TipoUsuario: "Cliente",
        IsActivo: true,
        CreatedAt: DateTime.UtcNow,
        UpdatedAt: null,
        DeletedAt: null);

    private void ConfigurarClienteParaCrear(int edad)
    {
        _clienteRepository
            .Setup(r => r.FindByUserId(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente(edad));
        _usuarioService
            .Setup(u => u.GetByIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<UsuarioDetalleDto, DomainError>(CrearUsuario()));
    }

    private void ConfigurarClientePorUsuario() =>
        _clienteRepository
            .Setup(r => r.FindByUserId(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente(30));

    private void ConfigurarOficina() =>
        _repository
            .Setup(r => r.GetOficinaById(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oficina { Id = 1, Horario = "08:00-21:00" });

    /// <summary>Configura cliente, oficina y disponibilidad correcta del vehículo. Devuelve el vehículo.</summary>
    private Vehiculo ConfigurarCreacionHastaDisponibilidad(int edad)
    {
        ConfigurarClienteParaCrear(edad);
        ConfigurarOficina();

        var vehiculo = CrearVehiculo();
        _disponibilidad
            .Setup(d => d.EstaDisponibleAsync("vehiculo01", It.IsAny<DateTime>(), It.IsAny<DateTime>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<Vehiculo, DomainError>(vehiculo));
        return vehiculo;
    }

    /// <summary>El repositorio devuelve la reserva con Id 77 y código RES077 (como haría la BD).</summary>
    private void ConfigurarCreateRepositorio() =>
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<Reserva>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Reserva r, CancellationToken _) =>
            {
                r.Id = 77;
                r.CodigoRefencia = "RES077";
                return r;
            });

    private void ConfigurarCreateLineasOk()
    {
        _lineaService
            .Setup(l => l.CreateLineasReservaAsync(It.IsAny<List<LineaReserva>>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<LineaReserva> lineas, int _, CancellationToken _) => Result.Success<List<LineaReserva>, DomainError>(lineas));
        _lineaService
            .Setup(l => l.CalculateTotalByLineas(It.IsAny<List<LineaReserva>>()))
            .Returns(200m);
    }

    private void ConfigurarPagoInicialOk() =>
        _pagoService
            .Setup(p => p.CrearPagoAsync(It.IsAny<long>(), It.IsAny<decimal>(), TipoOperacionPago.PagoInicial, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<PagoResponseDto, DomainError>(new PagoResponseDto()));

    /// <summary>Configura lo que necesita NotificarByEmailCambioEstadoAsync para enviar el correo.</summary>
    private void ConfigurarNotificacion()
    {
        _clienteRepository
            .Setup(c => c.FindByIdAsync(ClienteId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearCliente(30));
        _usuarioService
            .Setup(u => u.GetByIdAsync(UsuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<UsuarioDetalleDto, DomainError>(CrearUsuario()));
    }

    private void ConfigurarReservaPorCodigo(Reserva reserva) =>
        _repository
            .Setup(r => r.GetReservaByCodigoReferenciaAsync(reserva.CodigoRefencia!, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);

    private void ConfigurarBloqueoFalla() =>
        _vehiculoRepository
            .Setup(v => v.BloquearVehiculoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException("No se pudo bloquear el vehículo"));

    private void ConfigurarUpdateStatus(Reserva reserva, Estado nuevoEstado)
    {
        _repository
            .Setup(r => r.GetByIdAsync(reserva.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);
        _repository
            .Setup(r => r.UpdateStatusAsync(reserva.CodigoRefencia!, It.IsAny<ReservaUpdateStatusRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearReserva(nuevoEstado));
    }

    /// <summary>Deja preparado un cambio de vehículo que llega hasta el commit sin errores.</summary>
    private void ConfigurarUpdateVehicleOk()
    {
        var reserva = CrearReserva(Estado.Pendiente);
        reserva.Lineas = [new LineaReserva { Tipo = TipoLinea.Vehiculo, Cantidad = 2, PrecioUnitario = 40m }];
        ConfigurarReservaPorCodigo(reserva);

        _disponibilidad
            .Setup(d => d.EstaDisponibleAsync("vehiculo02", It.IsAny<DateTime>(), It.IsAny<DateTime>(), reserva.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<Vehiculo, DomainError>(CrearVehiculo()));
        _repository
            .Setup(r => r.UpdateVehicleAsync("RES001", It.IsAny<ReservaUpdateVehicleRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearReserva(Estado.Pendiente));
        _lineaService
            .Setup(l => l.CalculateTotalByLineas(It.IsAny<List<LineaReserva>>()))
            .Returns(80m);
        ConfigurarPagoInicialOk();
    }

    /// <summary>Prepara una reserva confirmada cuya recogida fue hace 2 horas (no presentada).</summary>
    private Reserva ConfigurarNoPresentado(EstadoEnum estadoVehiculo)
    {
        var reserva = CrearReserva(Estado.Confirmada);
        reserva.FechaRecogida = DateTime.UtcNow.AddHours(-2);
        reserva.FechaDevolucion = DateTime.UtcNow.AddDays(2);
        reserva.Cliente = CrearCliente(30);
        reserva.Vehiculo = new Vehiculo { Id = "vehiculo01", Modelo = "Ibiza", Estado = estadoVehiculo };

        _repository
            .Setup(r => r.GetReservasNoPresentadasAsync(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([reserva]);
        _repository
            .Setup(r => r.GetByIdAsync(reserva.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(reserva);
        ConfigurarNotificacion();

        return reserva;
    }
}
