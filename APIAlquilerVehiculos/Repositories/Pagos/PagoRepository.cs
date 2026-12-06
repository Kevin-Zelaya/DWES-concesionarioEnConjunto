using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models.Reservas;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.Repositories.Pagos;

public class PagoRepository(AppDbContext context) : IPagoRepository
{
    public async Task<Reserva?> GetReservaByIdAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        return await context.Reservas
            .FirstOrDefaultAsync(r => r.Id == reservaId, ct);
    }

    // Obtener todos los pagos de una reserva.
    public async Task<List<Pago>> GetPagosByReservaAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        return await context.Pagos
            .AsNoTracking()
            .Where(p => p.ReservaId == reservaId)
            .OrderBy(p => p.Id)
            .ToListAsync(ct);
    }

    // Obtener un pago concreto.
    public async Task<Pago?> GetPagoByIdAsync(
        long pagoId,
        CancellationToken ct = default)
    {
        return await context.Pagos
            .FirstOrDefaultAsync(p => p.Id == pagoId, ct);
    }

    // Obtener una operación pendiente de una reserva.
    public async Task<Pago?> GetPagoPendienteByReservaAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        return await context.Pagos
            .FirstOrDefaultAsync(p =>
                p.ReservaId == reservaId &&
                p.Estado == EstadoPago.Pendiente,
                ct);
    }

    // Comprobar si existen operaciones pendientes.
    public async Task<bool> TienePagosPendientesAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        return await context.Pagos
            .AnyAsync(p =>
                p.ReservaId == reservaId &&
                p.Estado == EstadoPago.Pendiente,
                ct);
    }

    // Crear una nueva operación de pago.
    public async Task AddPagoAsync(
        Pago pago,
        CancellationToken ct = default)
    {
        await context.Pagos.AddAsync(pago, ct);
    }

    // Actualizar el estado de una operación.
    public async Task UpdateEstadoPagoAsync(
        long pagoId,
        EstadoPago estado,
        CancellationToken ct = default)
    {
        var pago = await context.Pagos
            .FirstOrDefaultAsync(p => p.Id == pagoId, ct);

        if (pago is null)
            return;

        pago.Estado = estado;
    }

    public async Task<Pago?> GetPagoInicialPendienteAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        return await context.Pagos
            .FirstOrDefaultAsync(p =>
                p.ReservaId == reservaId &&
                p.TipoOperacion == TipoOperacionPago.PagoInicial &&
                p.Estado == EstadoPago.Pendiente,
                ct);
    }

    public async Task<Pago?> GetPagoTardioPendienteAsync(
        long reservaId,
        CancellationToken ct = default)
    {
        return await context.Pagos
            .FirstOrDefaultAsync(
                p => p.ReservaId == reservaId &&
                    p.TipoOperacion == TipoOperacionPago.PagoTardio &&
                    p.Estado == EstadoPago.Pendiente,
                ct);
    }
}