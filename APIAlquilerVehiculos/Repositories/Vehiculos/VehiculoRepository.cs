using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.Models;
using APIAlquilerVehiculos.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.Repositories.Vehiculos;

/// <summary>
/// Repositorio de Vehículos repository, acede a la base de datos desde el _context y gestiona la persistencia de datos
/// </summary>
public class VehiculoRepository : IVehiculosRepository
{
    /// <summary>
    /// Conexion entre la base de datos y el programa
    /// </summary>
    public AppDbContext _context;
    
    public VehiculoRepository(AppDbContext context)
    {
        _context = context;
    }
    
    /// <inheritdoc cref="GetAllAsync"/>
    public async Task<List<Vehiculo>> GetAllAsync(CancellationToken ct = default)
    {
        // IgnoreQueryFilters: para no perder los coches cuya marca esté dada de baja
        return await _context.Vehiculos.IgnoreQueryFilters().AsNoTracking().Where(v=> v.Activo == true )
        .Include(v => v.Marca)
        .Include(v => v.Album)
        .ThenInclude(a => a.Imagenes)
        .ToListAsync(ct);
    }
    
    /// <inheritdoc cref="GetPaginatedVehiculosAsync"/>
    public async Task<(List<Vehiculo> items, int count, int totalPages, bool HasPreviousPage, bool HasNextPage)>
        GetPaginatedVehiculosAsync
        (int pageNumber, int pageSize, CancellationToken ct = default)
    {
        // Obtener todos los registros disponibles
        var query = _context.Vehiculos.IgnoreQueryFilters().AsNoTracking().Where(v => v.Activo).Include(v => v.Marca).Include(v => v.Album).ThenInclude(a => a.Imagenes);

        // Calcular el total de registros
        int count = await query.CountAsync(ct);

        // Calcular el número total de páginas
        int totalPages = (int)Math.Ceiling((double)count / pageSize);

        // Obtener los vehiculos de la página solicitada
        List<Vehiculo> vehiculos = await query
            .OrderBy(f => f.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        bool hasPreviousPage = pageNumber > 1;
        bool hasNextPage = pageNumber < totalPages;

        return (vehiculos, count, totalPages, hasPreviousPage, hasNextPage);
    }

    /// <inheritdoc cref="GetByIdAsync"/>
    public async Task<Vehiculo?> GetByIdAsync(string id,  CancellationToken ct = default)
    {
        return await _context.Vehiculos.IgnoreQueryFilters().AsNoTracking()
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .FirstOrDefaultAsync(v => v.Id == id && v.Activo == true,ct);
    }

    public async Task<List<Vehiculo>> GetByCategoriaAsync(CategoriaEnum categoria, CancellationToken ct = default)
    {
        return await _context.Vehiculos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(v => v.categoria == categoria && v.Activo)
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .ToListAsync(ct);
}

    /// <inheritdoc cref="GetByMatriculaAsync"/>
    public async Task<Vehiculo?> GetByMatriculaAsync(string matricula,  CancellationToken ct = default)
    {
        return await _context.Vehiculos.IgnoreQueryFilters().AsNoTracking()
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .FirstOrDefaultAsync(v => v.Matricula == matricula && v.Activo == true, ct);
    }

    /// <inheritdoc cref="CreateAsync"/>
    public async Task<Vehiculo> CreateAsync(Vehiculo obj,  CancellationToken ct = default)
    {
        obj.CreatedAt = DateTime.UtcNow;
        obj.UpdatedAt = DateTime.UtcNow;
        obj.Activo = true;
        obj.Id = null!;

        _context.Vehiculos.Add(obj);
        await _context.SaveChangesAsync(ct);
        await _context.Entry(obj)
            .Reference(v => v.Album)
            .LoadAsync(ct);
        return obj;
    }
    
    /// <inheritdoc cref="UpdateAsync"/>
    public async Task<Vehiculo?> UpdateAsync(Vehiculo obj,  CancellationToken ct = default)
    {
        var response = await _context.Vehiculos
            .FirstOrDefaultAsync(v => v.Id == obj.Id && v.Activo,ct);

        if (response == null)
            return null;

        var createdAt = response.CreatedAt;
        
        obj.CreatedAt = createdAt;
        obj.UpdatedAt = DateTime.UtcNow;
        
        _context.Entry(response).CurrentValues.SetValues(obj);
        
        await _context.SaveChangesAsync(ct);

        return response;
    }

    /// <inheritdoc cref="UpdateEstado"/>
    public async Task<Vehiculo?> UpdateEstado(string id, EstadoEnum estadoEnum,  CancellationToken ct = default)
    {
        var response = await _context.Vehiculos
            .IgnoreQueryFilters()
            .Include(v => v.Marca)
            .Include(v => v.Album)
            .ThenInclude(a => a.Imagenes)
            .FirstOrDefaultAsync(v => v.Id == id && v.Activo == true, ct); 
        if (response == null) return null;

        response.UpdatedAt = DateTime.UtcNow;
        response.Estado = estadoEnum;

        if (estadoEnum == EstadoEnum.Retirado)
        {
            response.DeletedAt = DateTime.UtcNow;
            response.Activo = false;
        }

        _context.Entry(response).CurrentValues.SetValues(response);
        await _context.SaveChangesAsync(ct);

        return response;
    }

    /// <inheritdoc cref="DeleteAsync"/>
    public async Task<bool> DeleteAsync(string id ,  CancellationToken ct = default)
    {
        var objt = await _context.Vehiculos.FirstOrDefaultAsync(v=> v.Id == id && v.Activo == true,ct); 
        if (objt == null) return false;

        objt.Matricula = $"{objt.Matricula}(ELIMINADO)";
        objt.UpdatedAt = DateTime.UtcNow;
        objt.DeletedAt = DateTime.UtcNow;
        objt.Activo = false;
        objt.Estado = EstadoEnum.Retirado;
        
        await _context.SaveChangesAsync(ct);

        return true;
    }

    /// <inheritdoc cref="BloquearVehiculoAsync"/>
    public async Task BloquearVehiculoAsync(string vehiculoId, CancellationToken ct = default)
    {
        await _context.Vehiculos
            .FromSqlInterpolated(
                $"SELECT * FROM \"Vehiculos\" WHERE \"Id\" = {vehiculoId} FOR UPDATE")
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(v => v.Id)
            .FirstOrDefaultAsync(ct);
    }
}