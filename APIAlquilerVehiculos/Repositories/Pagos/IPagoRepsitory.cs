using APIAlquilerVehiculos.Models.Reservas;

namespace APIAlquilerVehiculos.Repositories.Pagos;

public interface IPagoRepository
{
    /// <summary>
    /// Obtiene una reserva por su identificador.
    /// </summary>
    /// <param name="reservaId">Identificador de la reserva.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    /// <returns>Reserva encontrada o null si no existe.</returns>
    Task<Reserva?> GetReservaByIdAsync(long reservaId, CancellationToken ct = default);

    /// <summary>
    /// Obtiene todos los pagos asociados a una reserva.
    /// </summary>
    /// <param name="reservaId">Identificador de la reserva.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    /// <returns>Listado de pagos de la reserva.</returns>
    Task<List<Pago>> GetPagosByReservaAsync(long reservaId, CancellationToken ct = default);

    /// <summary>
    /// Obtiene un pago por su identificador.
    /// </summary>
    /// <param name="pagoId">Identificador del pago.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    /// <returns>Pago encontrado o null si no existe.</returns>
    Task<Pago?> GetPagoByIdAsync(long pagoId, CancellationToken ct = default);

    /// <summary>
    /// Obtiene una operación de pago pendiente de una reserva.
    /// </summary>
    /// <param name="reservaId">Identificador de la reserva.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    /// <returns>Pago pendiente o null si no existe.</returns>
    Task<Pago?> GetPagoPendienteByReservaAsync(long reservaId, CancellationToken ct = default);

    /// <summary>
    /// Comprueba si una reserva tiene operaciones de pago pendientes.
    /// </summary>
    /// <param name="reservaId">Identificador de la reserva.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    /// <returns>True si existen pagos pendientes; false en caso contrario.</returns>
    Task<bool> TienePagosPendientesAsync(long reservaId, CancellationToken ct = default);

    /// <summary>
    /// Registra una nueva operación de pago.
    /// </summary>
    /// <param name="pago">Pago que se desea registrar.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    Task AddPagoAsync(Pago pago, CancellationToken ct = default);

    /// <summary>
    /// Actualiza el estado de una operación de pago.
    /// </summary>
    /// <param name="pagoId">Identificador del pago.</param>
    /// <param name="estado">Nuevo estado del pago.</param>
    /// <param name="ct">Token para cancelar la operación.</param>
    Task UpdateEstadoPagoAsync(long pagoId, EstadoPago estado, CancellationToken ct = default);
    
    /// <summary>
    /// Obtiene el pago inicial pendiente asociado a una reserva.
    /// </summary>
    /// <param name="reservaId">Identificador de la reserva.</param>
    /// <param name="ct">Token de cancelación.</param>
    /// <returns>El pago inicial pendiente o null si no existe.</returns>
    Task<Pago?> GetPagoInicialPendienteAsync(long reservaId, CancellationToken ct = default);

    Task<Pago?> GetPagoTardioPendienteAsync(long reservaId, CancellationToken ct = default);
}