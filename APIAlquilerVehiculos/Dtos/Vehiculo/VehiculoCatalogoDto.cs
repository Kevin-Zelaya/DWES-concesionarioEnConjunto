using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Imagenes;

namespace APIAlquilerVehiculos.Dtos.Vehiculo;

/// <summary>
/// Objeto de transferencia de respuesta de vehiculo con  parametros adaptados al lo necesitado en el catalogo
/// </summary>
public class VehiculoCatalogoResponseDto
{
    public string Matricula { get; set; } = string.Empty;

    /// <summary>
    /// Valoracion media de el vehiculo, si no tiene valoraciones sera 0
    /// </summary>
    public decimal valoracion { get; set; }
    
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

    /// <summary>
    /// Fotos del vehiculo
    /// </summary>
    public List<Imagen> Fotos { get; set; } = [];

    public EstadoEnum Estado { get; set; }

    /// <summary>
    /// La suma de el precio por dia multiplicado por el numero de dias entre la fecha de inicio y la fecha final
    /// </summary>
    public decimal PrecioDeAlquilerSegunfechas { get; set; }
    
    
}