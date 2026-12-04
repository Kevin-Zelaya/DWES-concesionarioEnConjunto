using APIAlquilerVehiculos.Models.Imagenes;

namespace APIAlquilerVehiculos.Repositories.ImagenRepository;

/// <summary>
/// Interfaz para operaciones de repositorio relacionadas con imágenes y álbumes.
/// </summary>
public interface IImagenRepository
{
    /// <summary>
    /// Obtiene un álbum por su ID, incluyendo sus imágenes asociadas.
    /// </summary>
    /// <param name="albumId"> El ID del álbum a obtener.</param>
    /// <returns></returns>
    public Task<Album?> GetAlbumByIdAsync(long albumId);
    
    /// <summary>
    /// Crea un nuevo álbum en la base de datos.
    /// </summary>
    /// <param name="album"> El álbum a crear.</param>
    /// <returns> El álbum creado.</returns>
    public Task<Album?> CreateAlbumAsync();
    
    /// <summary>
    /// Elimina un álbum por su ID, incluyendo todas las imágenes asociadas.
    /// de manera lógica, es decir, marcando como inactivo en la base de datos.
    /// </summary>
    /// <param name="albumId"> El ID del álbum a eliminar.</param>
    /// <returns></returns>
    public Task<bool> DeleteAlbumAsync(long albumId);
    
    /// <summary>
    /// Obtiene una imagen por su ID.
    /// </summary>
    /// <param name="imagenId"> El ID de la imagen a obtener.</param>
    /// <returns></returns>
    public Task<Imagen?> GetImagenByIdAsync(Guid imagenId);
    
    /// <summary>
    /// Agrega una nueva imagen a un álbum.
    /// Y la guarda en la base de datos, asociándola al álbum correspondiente.
    /// </summary>
    /// <param name="filename"> El nombre del archivo de la imagen a agregar.</param>
    /// <param name="albumId"> El ID del álbum al que agregar la imagen.</param>
    /// <param name="ct"> Token de cancelación.</param>
    /// <returns></returns>
    public Task<Imagen?> AddImagenAsync(string filename, long albumId,CancellationToken ct = default);
    
    
    /// <summary>
    /// Elimina una imagen por su ID.
    /// Y la borra de la base de datos, así como del almacenamiento físico si es necesario.
    /// de manera fisica
    /// </summary>
    /// <param name="imagenId"> El ID de la imagen a eliminar.</param>
    /// <param name="albumId"> El ID del álbum al que pertenece la imagen.</param>
    /// <param name="ct"> Token de cancelación.</param>
    /// <returns></returns>
    public Task<bool> DeleteImagenAsync(Guid imagenId, long albumId,CancellationToken ct = default);
}