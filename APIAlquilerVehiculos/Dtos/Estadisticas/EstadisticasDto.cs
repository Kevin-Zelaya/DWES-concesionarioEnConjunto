
namespace APIAlquilerVehiculos.Dtos.Estadisticas;

/// <summary>
/// Representa las estadísticas de reservas realizadas por cada modelo de vehículo.
/// </summary>
public class EstadisticaModeloDto
{
    /// <summary>
    /// Mes al que corresponden las estadísticas.
    /// </summary>
    public DateOnly Mes { get; set; }

    /// <summary>
    /// Nombre del modelo del vehículo.
    /// </summary>
    public string Modelo { get; set; } = string.Empty;

    /// <summary>
    /// Número total de reservas realizadas para este modelo.
    /// </summary>
    public int TotalReservas { get; set; }
}

/// <summary>
/// Representa las estadísticas de contratación de pólizas.
/// </summary>
public class EstadisticaPolizaDto
{
    /// <summary>
    /// Mes al que corresponden las estadísticas.
    /// </summary>
    public DateOnly Mes { get; set; }

    /// <summary>
    /// Nombre de la póliza contratada.
    /// </summary>
    public string Poliza { get; set; } = string.Empty;

    /// <summary>
    /// Número total de veces que se ha contratado esta póliza.
    /// </summary>
    public int TotalContrataciones { get; set; }
}

/// <summary>
/// Representa las estadísticas de alquileres agrupados por categoría de vehículo.
/// </summary>
public class EstadisticaCategoriaDto
{
    /// <summary>
    /// Mes al que corresponden las estadísticas.
    /// </summary>
    public DateOnly Mes { get; set; }

    /// <summary>
    /// Categoría del vehículo alquilado.
    /// </summary>
    public string Categoria { get; set; } = string.Empty;

    /// <summary>
    /// Número total de alquileres realizados en esta categoría.
    /// </summary>
    public int TotalAlquileres { get; set; }
}

/// <summary>
/// Representa las estadísticas diarias de ocupación de la flota de vehículos.
/// </summary>
public class EstadisticaOcupacionDto
{
    /// <summary>
    /// Fecha del día al que corresponden las estadísticas de ocupación.
    /// </summary>
    public DateOnly FechaDia { get; set; }

    /// <summary>
    /// Número total de vehículos activos en la flota.
    /// </summary>
    public int TotalVehiculos { get; set; }

    /// <summary>
    /// Número de vehículos que se encuentran ocupados durante ese día.
    /// </summary>
    public int VehiculosOcupados { get; set; }

    /// <summary>
    /// Porcentaje de ocupación de la flota durante ese día.
    /// </summary>
    public double PorcentajeOcupacion { get; set; }
}
