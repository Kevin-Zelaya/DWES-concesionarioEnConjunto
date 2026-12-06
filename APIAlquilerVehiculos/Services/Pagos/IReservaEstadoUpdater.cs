using APIAlquilerVehiculos.Errors.Common;
using CSharpFunctionalExtensions;

/// <summary>
/// Define operaciones para actualizar el estado de una reserva sin depender directamente del servicio de reservas.
/// </summary>
public interface IReservaEstadoUpdater
{
/// <summary>
/// Confirma una reserva mediante su identificador.
/// </summary>
/// <param name="reservaId">Identificador de la reserva.</param>
/// <param name="ct">Token de cancelación.</param>
/// <returns>Resultado de la operación.</returns>
Task<Result<bool, DomainError>> ConfirmarReservaAsync(long reservaId, CancellationToken ct = default);
}