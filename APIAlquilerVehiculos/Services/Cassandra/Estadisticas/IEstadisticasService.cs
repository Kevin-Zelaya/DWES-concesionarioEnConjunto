using APIAlquilerVehiculos.Dtos.Estadisticas;

namespace APIAlquilerVehiculos.Services.Cassandra.Estadisticas;

/// <summary>
/// Define las operaciones para calcular y consultar las estadísticas de gestión.
/// </summary>
public interface IEstadisticasService
{
    Task CalcularEstadisticasReservasMesAsync( DateOnly mes,CancellationToken ct = default);

    Task<List<EstadisticaModeloDto>> ObtenerEstadisticasModelosAsync(DateOnly? mes = null);
    Task<List<EstadisticaPolizaDto>> ObtenerEstadisticasPolizasAsync(DateOnly? mes = null);
    Task<List<EstadisticaCategoriaDto>> ObtenerEstadisticasCategoriasAsync(DateOnly? mes = null);
    Task<List<EstadisticaOcupacionDto>> ObtenerEstadisticasOcupacionAsync(DateOnly? mes = null);
}