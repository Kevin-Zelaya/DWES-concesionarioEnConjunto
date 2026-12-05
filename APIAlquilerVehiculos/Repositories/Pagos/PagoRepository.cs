using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models.Reservas;
using Microsoft.EntityFrameworkCore;
using RESPite.Messages;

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

    

    public async Task AddPagoAsync(
        Pago pago,
        CancellationToken ct = default)
    {
        context.Pagos.Add(pago);

        await context.SaveChangesAsync(ct);
    }

    public async Task DevolverPagoAsync(
        decimal penalizacion,
        long reservaId,
        CancellationToken ct = default)
    {
        var pago = await context.Pagos
            .FirstOrDefaultAsync(p => p.ReservaId == reservaId, ct);

        if (pago != null)
        {
            pago.Importe = penalizacion;
            pago.Estado = EstadoPago.Reembolsado;
            await context.SaveChangesAsync(ct);
        }
    }
}
