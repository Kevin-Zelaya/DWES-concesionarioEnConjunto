namespace APIAlquilerVehiculos.GraphQL.Dtos;

/// <summary>
/// Vista de vehículo para el panel de administración GraphQL.
/// No expone la entidad completa: solo los campos útiles para administración.
/// </summary>
public record VehiculoAdminDto(
    string? Id,
    string Matricula,
    string? Marca,
    string? Modelo,
    string Categoria,
    string Estado,
    decimal PrecioPorDia
);

/// <summary>
/// Vista de cliente para el panel de administración GraphQL.
/// </summary>
public record ClienteAdminDto(
    long Id,
    string Nombre,
    string Apellidos,
    string? Email
);

/// <summary>
/// Línea de una reserva en la vista de administración.
/// </summary>
public record LineaReservaAdminDto(
    string Tipo,
    string Concepto,
    int Cantidad,
    decimal PrecioUnitario,
    decimal Subtotal
);

/// <summary>
/// Pago de una reserva en la vista de administración.
/// Nunca expone datos de tarjeta (TarjetaCifrada, UltimosCuatroDigitos, ReferenciaPasarela).
/// </summary>
public record PagoAdminDto(
    decimal Importe,
    string Estado,
    DateTime Fecha,
    string MarcaTarjeta
);

/// <summary>
/// Reserva en la vista de administración GraphQL.
/// Vehiculo y Cliente vienen cargados; Lineas y Pagos solo en el historial del cliente.
/// </summary>
public record ReservaAdminDto(
    long Id,
    string? CodigoReferencia,
    DateTime FechaCreacion,
    DateTime FechaRecogida,
    DateTime FechaDevolucion,
    string Estado,
    string Categoria,
    decimal PrecioTotal,
    int DiasAlquiler,
    VehiculoAdminDto? Vehiculo,
    ClienteAdminDto? Cliente,
    List<LineaReservaAdminDto>? Lineas,
    List<PagoAdminDto>? Pagos
);

/// <summary>
/// Vehículo en mantenimiento con la fecha de entrada del parte de taller abierto.
/// </summary>
public record VehiculoMantenimientoDto(
    VehiculoAdminDto Vehiculo,
    DateTime? FechaEntrada,
    string? DescripcionParte
);

/// <summary>
/// Facturación agrupada por categoría de vehículo y mes.
/// </summary>
public record FacturacionCategoriaMesDto(
    string Categoria,
    int Anio,
    int Mes,
    decimal TotalFacturado,
    int NumeroPagos,
    decimal ImporteMedio
);
