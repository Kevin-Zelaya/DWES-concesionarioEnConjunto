using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Errors.Pagos;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories.Pagos;
using CSharpFunctionalExtensions;

public class ReservaEstadoUpdater(
    IPagoRepository _pagoRepository,
    IReservaRepository _reservaRepository,
    IUnitOfWork _unitOfWork
) : IReservaEstadoUpdater
{
    public async Task<Result<bool, DomainError>> ConfirmarReservaAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        var reserva = await _pagoRepository.GetReservaByIdAsync(reservaId, ct);

        if (reserva is null)
            return Result.Failure<bool, DomainError>(
                PagoErrors.ReservaNotFound(reservaId));

        reserva.Estado = Estado.Confirmada;

        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success<bool, DomainError>(true);
    }
}