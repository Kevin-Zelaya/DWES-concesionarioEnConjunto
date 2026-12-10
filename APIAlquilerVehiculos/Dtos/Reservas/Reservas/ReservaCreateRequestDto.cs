using APIAlquilerVehiculos.Models.Enums;

public record ReservaCreateRequestDto(
    long ClienteId,
    string VehiculoId,
    DateTime FechaRecogida,
    DateTime FechaDevolucion,
    List<LineaReservaCreateRequestDto> Lineas
);
public record ReservaCreateByCategoryRequestDto(
    long ClienteId,
    CategoriaEnum Categoria,
    DateTime FechaRecogida,
    DateTime FechaDevolucion,
    List<LineaReservaCreateRequestDto> Lineas
);

public record LineaReservaCreateRequestDto(
    TipoLinea Tipo,
    long TipoId,
    int Cantidad
);