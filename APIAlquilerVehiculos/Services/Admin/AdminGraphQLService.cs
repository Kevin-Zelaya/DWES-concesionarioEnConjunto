using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.GraphQL.Dtos;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Reservas;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.Services.Admin;

/// <summary>
/// Implementación de <see cref="IAdminGraphQLService"/>.
/// Solo lectura: nunca escribe en base de datos (RF-42).
/// </summary>
public class AdminGraphQLService(AppDbContext context) : IAdminGraphQLService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ReservaAdminDto>> GetReservasPorPeriodoAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default)
    {
        var (inicio, fin) = NormalizarPeriodo(desde, hasta);

        var reservas = await context.Reservas
            .AsNoTracking()
            .Include(r => r.Vehiculo).ThenInclude(v => v!.Marca)
            .Include(r => r.Cliente).ThenInclude(c => c!.Usuario)
            .Where(r => r.FechaRecogida >= inicio && r.FechaRecogida < fin)
            .OrderBy(r => r.FechaRecogida)
            .ToListAsync(ct);

        return reservas.Select(r => MapReserva(r)).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VehiculoMantenimientoDto>> GetVehiculosEnMantenimientoAsync(
        CancellationToken ct = default)
    {
        var vehiculos = await context.Vehiculos
            .AsNoTracking()
            .Include(v => v.Marca)
            .Where(v => v.Estado == EstadoEnum.EnMantenimiento)
            .OrderBy(v => v.Matricula)
            .ToListAsync(ct);

        var ids = vehiculos
            .Where(v => v.Id is not null)
            .Select(v => v.Id!)
            .ToList();

        var partesAbiertos = await context.Partes
            .AsNoTracking()
            .Where(p => p.Estado == EstadoParte.Abierto && ids.Contains(p.VehiculoId))
            .ToListAsync(ct);

        return vehiculos.Select(v =>
        {
            var partesDelVehiculo = partesAbiertos
                .Where(p => p.VehiculoId == v.Id)
                .OrderBy(p => p.FechaApertura)
                .ToList();

            return new VehiculoMantenimientoDto(
                MapVehiculo(v),
                partesDelVehiculo.Select(p => (DateTime?)p.FechaApertura).Min(),
                partesDelVehiculo.FirstOrDefault()?.Descripcion);
        }).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FacturacionCategoriaMesDto>> GetFacturacionPorCategoriaYMesAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default)
    {
        var (inicio, fin) = NormalizarPeriodo(desde, hasta);

        var pagos = await context.Pagos
            .AsNoTracking()
            .Include(p => p.Reserva)
            .Where(p => p.Estado == EstadoPago.Completado && p.Fecha >= inicio && p.Fecha < fin)
            .ToListAsync(ct);

        return pagos
            .GroupBy(p => new { p.Reserva.Categoria, p.Fecha.Year, p.Fecha.Month })
            .Select(g => new FacturacionCategoriaMesDto(
                g.Key.Categoria.ToString(),
                g.Key.Year,
                g.Key.Month,
                g.Sum(p => p.Importe),
                g.Count(),
                g.Average(p => p.Importe)))
            .OrderBy(x => x.Categoria)
            .ThenBy(x => x.Anio)
            .ThenBy(x => x.Mes)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ReservaAdminDto>> GetHistorialClienteAsync(
        long clienteId, CancellationToken ct = default)
    {
        var reservas = await context.Reservas
            .AsNoTracking()
            .Include(r => r.Vehiculo).ThenInclude(v => v!.Marca)
            .Include(r => r.Cliente).ThenInclude(c => c!.Usuario)
            .Include(r => r.Lineas)
            .Include(r => r.Pagos)
            .Where(r => r.ClienteId == clienteId)
            .OrderByDescending(r => r.FechaCreacion)
            .ToListAsync(ct);

        return reservas.Select(r => MapReserva(r, conDetalle: true)).ToList();
    }

    /// <summary>
    /// El parámetro 'hasta' se interpreta como día inclusivo:
    /// se convierte a límite exclusivo sumando un día.
    /// </summary>
    private static (DateTime Inicio, DateTime Fin) NormalizarPeriodo(DateTime desde, DateTime hasta)
    {
        return (desde.Date, hasta.Date.AddDays(1));
    }

    private static ReservaAdminDto MapReserva(Reserva r, bool conDetalle = false) => new(
        r.Id,
        r.CodigoRefencia,
        r.FechaCreacion,
        r.FechaRecogida,
        r.FechaDevolucion,
        r.Estado.ToString(),
        r.Categoria.ToString(),
        r.PrecioTotal,
        r.CalcularDiasAlquiler(),
        r.Vehiculo is null ? null : MapVehiculo(r.Vehiculo),
        r.Cliente is null ? null : new ClienteAdminDto(
            r.Cliente.Id,
            r.Cliente.Nombre,
            r.Cliente.Apellidos,
            r.Cliente.Usuario?.Email),
        conDetalle
            ? r.Lineas.Select(l => new LineaReservaAdminDto(
                l.Tipo.ToString(),
                l.Concepto,
                l.Cantidad,
                l.PrecioUnitario,
                l.Subtotal)).ToList()
            : null,
        conDetalle
            ? r.Pagos.Select(p => new PagoAdminDto(
                p.Importe,
                p.Estado.ToString(),
                p.Fecha,
                p.MarcaTarjeta.ToString())).ToList()
            : null);

    private static VehiculoAdminDto MapVehiculo(Models.Vehiculo v) => new(
        v.Id,
        v.Matricula,
        v.Marca?.Nombre,
        v.Modelo,
        v.categoria.ToString(),
        v.Estado.ToString(),
        v.precioPorDia);
}
