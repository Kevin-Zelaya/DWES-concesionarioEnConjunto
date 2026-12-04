namespace APIAlquilerVehiculos.Models.Imagenes;

/// <summary>
/// Representa un conjunto de imágenes asociadas a un recurso con sus URLs correspondientes.
/// </summary>
public class Imagen
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = null!;
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}