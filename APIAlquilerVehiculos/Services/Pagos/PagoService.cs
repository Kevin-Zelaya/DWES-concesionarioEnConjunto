using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Errors.Pagos;
using APIAlquilerVehiculos.Models.Pagos;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Repositories.Pagos;
using CSharpFunctionalExtensions;
using Serilog;

namespace APIAlquilerVehiculos.Services.Pagos;

public class PagoService(
    IPagoRepository _repository,
    IPasarelaPago _pasarela,
    ICifradorTarjeta _cifrador,
    IUnitOfWork _unitOfWork
) : IPagoService
{
    public async Task<Result<PagoResponseDto, DomainError>> CrearPagoAsync(
        long reservaId,
        decimal importe,
        TipoOperacionPago tipoOperacion,
        CancellationToken ct = default)
    {

        if (importe <= 0)
            return Result.Failure<PagoResponseDto, DomainError>(
                PagoErrors.ImporteInvalido());

        if (!Enum.IsDefined(tipoOperacion))
            return Result.Failure<PagoResponseDto, DomainError>(
                PagoErrors.TipoOperacionInvalido());

        var reserva = await _repository.GetReservaByIdAsync(reservaId, ct);

        if (reserva is null)
            return Result.Failure<PagoResponseDto, DomainError>(
                PagoErrors.ReservaNotFound(reservaId));

        var esDevolucion = tipoOperacion == TipoOperacionPago.DevolucionParcial ||
                        tipoOperacion == TipoOperacionPago.DevolucionTotal;

        if (tipoOperacion == TipoOperacionPago.PagoInicial)
        {
            var pagoPendiente = await _repository.GetPagoInicialPendienteAsync(
                reservaId, ct);

            if (pagoPendiente is not null)
            {
                pagoPendiente.Importe = importe;
                pagoPendiente.Fecha = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync(ct);

                return Result.Success<PagoResponseDto, DomainError>(
                    MapToResponse(pagoPendiente));
            }
        }

        var pago = new Pago
        {
            ReservaId = reservaId,
            Importe = importe,
            Divisa = "EUR",
            TipoOperacion = tipoOperacion,
            Estado = esDevolucion
                ? EstadoPago.Reembolsado
                : EstadoPago.Pendiente,
            MarcaTarjeta = MarcaTarjeta.Otra,
            Fecha = DateTime.UtcNow,
            UltimosCuatroDigitos = string.Empty,
            TarjetaCifrada = string.Empty,
            ReferenciaPasarela = string.Empty
        };
        Log.Information(
            "[PAGO-SERVICE] Estado: {Estado}, TipoOperacion: {TipoOperacion}, Importe: {Importe}",
            pago.Estado,
            pago.TipoOperacion,
            pago.Importe);
        await _repository.AddPagoAsync(pago, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return Result.Success<PagoResponseDto, DomainError>(
            MapToResponse(pago));
    }

    public async Task<Result<PagoResponseDto, DomainError>> CrearOActualizarPagoTardioAsync(
        long reservaId,
        decimal importeAdicional,
        CancellationToken ct = default)
    {
        if (importeAdicional <= 0)
            return Result.Failure<PagoResponseDto, DomainError>(
                PagoErrors.ImporteInvalido());

        var pagoPendiente = await _repository.GetPagoTardioPendienteAsync(
            reservaId, ct);

        if (pagoPendiente is not null)
        {
            pagoPendiente.Importe += importeAdicional;
            pagoPendiente.Fecha = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(ct);

            return Result.Success<PagoResponseDto, DomainError>(
                MapToResponse(pagoPendiente));
        }

        return await CrearPagoAsync(
            reservaId,
            importeAdicional,
            TipoOperacionPago.PagoTardio,
            ct);
    }

    public async Task<Result<PagoResponseDto, DomainError>> ProcesarPagoAsync(
        long reservaId,
        ProcesarPagoRequestDto request,
        CancellationToken ct = default)
    {
        var reserva = await _repository.GetReservaByIdAsync(reservaId, ct);

        if (reserva is null)
            return Result.Failure<PagoResponseDto, DomainError>(PagoErrors.ReservaNotFound(reservaId));

        var pagos = await _repository.GetPagosByReservaAsync(reservaId, ct);

        var pagosPendientes = pagos
            .Where(p => p.Estado == EstadoPago.Pendiente || p.Estado == EstadoPago.Fallido &&
                        (p.TipoOperacion == TipoOperacionPago.PagoInicial ||
                         p.TipoOperacion == TipoOperacionPago.PagoAdicional))
            .ToList();

        if (pagosPendientes.Count == 0)
            return Result.Failure<PagoResponseDto, DomainError>(PagoErrors.NoHayPagosPendientes());


        var importeTotal = pagosPendientes.Sum(p => p.Importe);

        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            var resultado = await _pasarela.ProcesarPagoAsync(
                request.NumeroTarjeta,
                importeTotal,
                ct);

            var nuevoEstado = resultado.Aprobado
                ? EstadoPago.Completado
                : EstadoPago.Fallido;

            foreach (var pagoPendiente in pagosPendientes)
            {
                var pago = await _repository.GetPagoByIdAsync(pagoPendiente.Id, ct);

                if (pago is null)
                    continue;

                pago.Estado = nuevoEstado;
                pago.MarcaTarjeta = ObtenerMarca(request.NumeroTarjeta);
                pago.UltimosCuatroDigitos = request.NumeroTarjeta[^4..];
                pago.TarjetaCifrada = _cifrador.Cifrar(request.NumeroTarjeta);
                pago.ReferenciaPasarela = resultado.Referencia;
            }


            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            var pagoResponse = await _repository.GetPagoByIdAsync(
                pagosPendientes.Last().Id,
                ct);

            return Result.Success<PagoResponseDto, DomainError>(
                MapToResponse(pagoResponse!));
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result.Failure<PagoResponseDto, DomainError>(PagoErrors.ErrorProcesarPago());
        }
    }

    private static MarcaTarjeta ObtenerMarca(string numero)
    {
        if (numero.StartsWith('4'))
            return MarcaTarjeta.Visa;

        if (numero.StartsWith("51") || numero.StartsWith("52") ||
            numero.StartsWith("53") || numero.StartsWith("54") ||
            numero.StartsWith("55"))
            return MarcaTarjeta.Mastercard;

        return MarcaTarjeta.Otra;
    }

    private static PagoResponseDto MapToResponse(Pago pago)
    {
        return new PagoResponseDto
        {
            Id = pago.Id,
            ReservaId = pago.ReservaId,
            Importe = pago.Importe,
            Divisa = pago.Divisa,
            Estado = pago.Estado,
            TipoOperacion = pago.TipoOperacion,
            MarcaTarjeta = pago.MarcaTarjeta,
            Fecha = pago.Fecha,
            UltimosCuatroDigitos = pago.UltimosCuatroDigitos
        };
    }
}