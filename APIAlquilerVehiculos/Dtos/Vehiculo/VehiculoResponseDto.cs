using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;

namespace APIAlquilerVehiculos.Dtos.Vehiculo;

/// <summary>
/// Objeto de transferencia de respuesta de vehiculo
/// </summary>
public class VehiculoResponseDto
{
    public string Id { get; set; } = string.Empty;
    
    public string Matricula { get; set; } = string.Empty;

    public long MarcaId { get; set; }

    /// <summary>
    /// Nombre de la marca del vehiculo
    /// </summary>
    public string Marca { get; set; } = string.Empty;

    public string Modelo { get; set; } = string.Empty;

    public string Acriss { get; set; } = string.Empty;

    public CategoriaEnum Categoria { get; set; }

    public long ConcesionarioId { get; set; }

    public string Color { get; set; } = string.Empty;

    public CombustibleEnum Combustible { get; set; }

    public double Maletero { get; set; }

    public int NumeroPlazas { get; set; }

    public double Autonomia { get; set; }

    public long Imagenes { get; set; }
    public List<Imagen> Fotos {get; set;}

    public EstadoEnum Estado { get; set; }

    public decimal PrecioPorDia { get; set; }

    public DateTime UltimaRevision { get; set; }

    public bool Activo { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}