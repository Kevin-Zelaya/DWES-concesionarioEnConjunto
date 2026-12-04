using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models.Imagenes;
using APIAlquilerVehiculos.storage;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.Repositories.ImagenRepository;

public class ImagenRepository(AppDbContext context, IStorageService storage) : IImagenRepository
{
    /// <inheritdoc cref="GetAlbumByIdAsync"/>
    public Task<Album?> GetAlbumByIdAsync(long albumId)
    {
        return context.Albums.Where(a => a.Id == albumId && a.Active)
            .Include(a => a.Imagenes.Where(i => i.Active))
            .FirstOrDefaultAsync();
    }

    /// <inheritdoc cref="CreateAlbumAsync"/>
    public async Task<Album?> CreateAlbumAsync()
    {
        await context.Albums.AddAsync(new ()
        {
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = null,
            Active = true
        });
        await context.SaveChangesAsync();
        return await context.Albums.OrderByDescending(a => a.Id).FirstOrDefaultAsync();
    }

    /// <inheritdoc cref="DeleteAlbumAsync"/>
    public async Task<bool> DeleteAlbumAsync(long albumId)
    {
        var album = await context.Albums.Include(album => album.Imagenes).FirstOrDefaultAsync(a => a.Id == albumId && a.Active);
        if (album == null)
            return false;

        album.Active = false;
        album.UpdatedAt = DateTime.UtcNow;
        album.DeletedAt = DateTime.UtcNow;

        foreach (var imagen in album.Imagenes)
        {
            imagen.Active = false;
            imagen.UpdatedAt = DateTime.UtcNow;
            imagen.DeletedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync();
        
        return true;
    }

    /// <inheritdoc cref="GetImagenByIdAsync"/>
    public async Task<Imagen?> GetImagenByIdAsync(Guid imagenId)
    {
        return await context.Imagenes.FirstOrDefaultAsync(i => i.Id == imagenId && i.Active);
    }

    /// <inheritdoc cref="AddImagenAsync"/>
    public async Task<Imagen?> AddImagenAsync(string filename, long albumId,CancellationToken ct = default)
    {
        var album = await context.Albums.FirstOrDefaultAsync(a => a.Id == albumId && a.Active, ct);
        if (album == null)
            return null;
        
        var imagen = new Imagen
        {
            FileName = storage.GetRelativePath(filename, "imagenes"),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            DeletedAt = null,
            Active = true
        };

        album.Imagenes.Add(imagen);
        await context.SaveChangesAsync(ct);

        return imagen;
    }
    

    /// <inheritdoc cref="DeleteImagenAsync"/>
    public async Task<bool> DeleteImagenAsync(Guid imagenId, long albumId,CancellationToken ct = default)
    {
        var album = await context.Albums.Include(album => album.Imagenes).FirstOrDefaultAsync(a => a.Id == albumId && a.Active, ct);
        if (album == null)
            return false;
        
        var imagen = await GetImagenByIdAsync(imagenId);
        if (imagen == null)
            return false;
        
        await storage.DeleteFileAsync(imagen.FileName);
        
        imagen.Active = false;
        imagen.UpdatedAt = DateTime.UtcNow;
        imagen.DeletedAt = DateTime.UtcNow;
        
        album.Imagenes.Remove(imagen);
            
        await context.SaveChangesAsync(ct);

        return true;
    }
}