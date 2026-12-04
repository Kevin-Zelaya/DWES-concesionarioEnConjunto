using APIAlquilerVehiculos.GraphQL.Dtos;

namespace APIAlquilerVehiculos.Services.Admin;

/// <summary>
/// Consultas GraphQL de administración (RF-41). Solo lectura.
/// </summary>
public interface IAdminGraphQLService
{
    /// <summary>
    /// Reservas cuyo día de recogida está dentro del periodo indicado,
    /// con su vehículo y su cliente.
    /// </summary>
    Task<IReadOnlyList<ReservaAdminDto>> GetReservasPorPeriodoAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default);

    /// <summary>
    /// Vehículos en mantenimiento con la fecha de entrada del parte de taller abierto.
    /// </summary>
    Task<IReadOnlyList<VehiculoMantenimientoDto>> GetVehiculosEnMantenimientoAsync(
        CancellationToken ct = default);

    /// <summary>
    /// Facturación (pagos aprobados) agrupada por categoría de vehículo y mes.
    /// </summary>
    Task<IReadOnlyList<FacturacionCategoriaMesDto>> GetFacturacionPorCategoriaYMesAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default);

    /// <summary>
    /// Historial completo de reservas de un cliente, con líneas, pagos, vehículo y cliente.
    /// </summary>
    Task<IReadOnlyList<ReservaAdminDto>> GetHistorialClienteAsync(
        long clienteId, CancellationToken ct = default);
}
