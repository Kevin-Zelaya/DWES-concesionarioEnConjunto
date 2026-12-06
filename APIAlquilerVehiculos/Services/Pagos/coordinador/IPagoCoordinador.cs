using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Errors.Common;
using CSharpFunctionalExtensions;

/// <summary>
/// Coordina las operaciones de pago y las acciones asociadas a las reservas.
/// </summary>
public interface IPagoCoordinador
{
/// <summary>
/// Procesa un pago y confirma la reserva si se trata de un pago inicial completado.
/// </summary>
/// <param name="reservaId">Identificador de la reserva.</param>
/// <param name="request">Datos necesarios para procesar el pago.</param>
/// <param name="ct">Token de cancelación.</param>
/// <returns>Resultado del pago procesado.</returns>
Task<Result<PagoResponseDto, DomainError>> ProcesarPagoAsync(long reservaId, ProcesarPagoRequestDto request, CancellationToken ct = default);
}