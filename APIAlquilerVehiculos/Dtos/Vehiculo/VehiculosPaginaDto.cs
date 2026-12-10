namespace APIAlquilerVehiculos.Dtos.Vehiculo;

/// <summary>
/// Página del listado de vehículos. Es lo que se devuelve y lo que se guarda en la caché.
/// </summary>
public record VehiculosPaginaDto(
    List<VehiculoResponseDto> Items,
    int Count,
    int TotalPages,
    bool HasPreviousPage,
    bool HasNextPage);
