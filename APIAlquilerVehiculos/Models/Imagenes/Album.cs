namespace APIAlquilerVehiculos.Models.Imagenes;

public class Album
{
    public long Id { get; set; }
    public List<Imagen> Imagenes { get; set; } = new List<Imagen>();
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}