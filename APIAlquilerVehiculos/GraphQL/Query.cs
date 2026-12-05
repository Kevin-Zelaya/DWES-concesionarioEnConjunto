using APIAlquilerVehiculos.GraphQL.Dtos;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Admin;
using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Types;

namespace APIAlquilerVehiculos.GraphQL;

/// <summary>
/// Query GraphQL de administración (RF-41). Solo lectura: ninguna escritura se hace por GraphQL (RF-42).
/// Protegida con JWT: solo Administrador, Responsable y Operario.
/// </summary>
[Authorize(Roles = new[] { Roles.Administrador, Roles.Responsable, Roles.Operario })]
public class Query
{
    /// <summary>
    /// Reservas de un periodo con su vehículo y su cliente.
    /// En REST sería un suplicio: aquí se resuelve en una sola petición.
    /// </summary>
    [GraphQLDescription("Reservas cuyo día de recogida está dentro del periodo, con vehículo y cliente")]
    public async Task<IReadOnlyList<ReservaAdminDto>> ReservasPorPeriodo(
        [GraphQLDescription("Fecha de inicio del periodo, formato yyyy-MM-dd (inclusive)")] string desde,
        [GraphQLDescription("Fecha de fin del periodo, formato yyyy-MM-dd (inclusive)")] string hasta,
        [Service] IAdminGraphQLService service,
        CancellationToken ct = default)
    {
        var (inicio, fin) = ParsePeriodo(desde, hasta);
        return await service.GetReservasPorPeriodoAsync(inicio, fin, ct);
    }

    /// <summary>
    /// Vehículos en mantenimiento con la fecha de entrada del parte de taller abierto.
    /// </summary>
    [GraphQLDescription("Vehículos en mantenimiento con su fecha de entrada")]
    public async Task<IReadOnlyList<VehiculoMantenimientoDto>> VehiculosEnMantenimiento(
        [Service] IAdminGraphQLService service,
        CancellationToken ct = default)
    {
        return await service.GetVehiculosEnMantenimientoAsync(ct);
    }

    /// <summary>
    /// Facturación por categoría de vehículo y mes (pagos aprobados).
    /// </summary>
    [GraphQLDescription("Facturación agrupada por categoría de vehículo y mes")]
    public async Task<IReadOnlyList<FacturacionCategoriaMesDto>> FacturacionPorCategoriaYMes(
        [GraphQLDescription("Fecha de inicio del periodo, formato yyyy-MM-dd (inclusive)")] string desde,
        [GraphQLDescription("Fecha de fin del periodo, formato yyyy-MM-dd (inclusive)")] string hasta,
        [Service] IAdminGraphQLService service,
        CancellationToken ct = default)
    {
        var (inicio, fin) = ParsePeriodo(desde, hasta);
        return await service.GetFacturacionPorCategoriaYMesAsync(inicio, fin, ct);
    }

    /// <summary>
    /// Historial completo de reservas de un cliente, con líneas, pagos, vehículo y cliente.
    /// </summary>
    [GraphQLDescription("Historial completo de reservas de un cliente")]
    public async Task<IReadOnlyList<ReservaAdminDto>> HistorialCliente(
        [GraphQLDescription("Identificador del cliente")] long clienteId,
        [Service] IAdminGraphQLService service,
        CancellationToken ct = default)
    {
        return await service.GetHistorialClienteAsync(clienteId, ct);
    }

    /// <summary>
    /// Parsea las fechas del periodo en formato yyyy-MM-dd.
    /// Lanza un error GraphQL claro si el formato no es válido.
    /// </summary>
    private static (DateTime Inicio, DateTime Fin) ParsePeriodo(string desde, string hasta)
    {
        if (!DateOnly.TryParse(desde, out var d) || !DateOnly.TryParse(hasta, out var h))
        {
            throw new GraphQLException(
                "Formato de fecha inválido. Usa yyyy-MM-dd (ejemplo: \"2026-01-01\").");
        }

        return (
            DateTime.SpecifyKind(d.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
            DateTime.SpecifyKind(h.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc));
    }
}
