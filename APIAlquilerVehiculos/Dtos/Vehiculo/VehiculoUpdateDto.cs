using APIAlquilerVehiculos.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace APIAlquilerVehiculos.Dtos.Vehiculo;

/// <summary>
/// Objeto de tranferencia de actualizacion de vehiculos
/// </summary>
public class VehiculoUpdateDto
{
    public string? Matricula { get; set; } = string.Empty;
    
    public long? MarcaId { get; set; }
    
    public string? Modelo { get; set; } = string.Empty;
    
    public string? Acriss { get; set; } = string.Empty;
    
    public CategoriaEnum? Categoria { get; set; }
    
    public long? ConcesionarioId { get; set; }
    
    public string? Color { get; set; } = string.Empty;
    
    public CombustibleEnum? Combustible { get; set; }

    [Range(0, double.MaxValue)]
    public double? Maletero { get; set; }

    [Range(1, 20)]
    public int? NumeroPlazas { get; set; }

    [Range(0, double.MaxValue)]
    public double? Autonomia { get; set; }

    public long? Imagenes { get; set; }
    
    public EstadoEnum? Estado { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? PrecioPorDia { get; set; }

    public DateTime? UltimaRevision { get; set; }

    public bool? Activo { get; set; }
}