using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Services.Pagos;
using CSharpFunctionalExtensions;

public class PagoCoordinador(
    IPagoService _pagoService,
    IReservaService _reservaService
) : IPagoCoordinador
{
    public async Task<Result<PagoResponseDto, DomainError>> ProcesarPagoAsync(
        long reservaId,
        ProcesarPagoRequestDto request,
        CancellationToken ct = default)
    {
        var resultado = await _pagoService.ProcesarPagoAsync(reservaId, request, ct);

        if (resultado.IsFailure)
            return resultado;

        var pago = resultado.Value;

        if (pago.TipoOperacion == TipoOperacionPago.PagoInicial &&
            pago.Estado == EstadoPago.Completado)
        {
            var actualizacion = await _reservaService.UpdateStatusAsync(
                pago.ReservaId,
                new ReservaUpdateStatusRequestDto(
                    Estado: Estado.Confirmada,
                    RowVersion: 0
                ),
                ct, true);

            if (actualizacion.IsFailure)
                return Result.Failure<PagoResponseDto, DomainError>(actualizacion.Error);
        }

        return resultado;
    }
}