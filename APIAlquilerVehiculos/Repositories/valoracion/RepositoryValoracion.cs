using System.Runtime.InteropServices.JavaScript;
using APIAlquilerVehiculos.Entities;
using APIAlquilerVehiculos.ratings.models;
using Microsoft.EntityFrameworkCore;

namespace APIAlquilerVehiculos.ratings.repository;

public class RepositoryValoracion: IRepository<Valoracion,string>
{
    public AppDbContext _context;
    
    public RepositoryValoracion (AppDbContext context)
    {
        _context = context;
    }
    
    public async Task<List<Valoracion>> GetAllAsync<T>()
    {
        return await _context.Valoraciones.Where(x => x.Activo).ToListAsync();
    }

    public async Task<Valoracion?> GetIdAsync(string id)
    {
        return await _context.Valoraciones.AsNoTracking().FirstOrDefaultAsync(x => x.Activo == true);
    }

    public async Task<Valoracion> CreateAsync(Valoracion obj)
    {
        obj.Createdfecha = DateTime.Now;
        obj.UpdateFecha = DateTime.Now;
        obj.Activo = true;
        _context.Valoraciones.Add(obj);
        await _context.SaveChangesAsync();
        
        return obj;
    }

    public async Task<Valoracion?> UpdateAsync(Valoracion obj)
    {
        var response = await _context.Valoraciones.FirstOrDefaultAsync(x => x.Activo == true);

        if (response != null) return null;

        var createdAt = response.Createdfecha;
        _context.Entry(response).CurrentValues.SetValues(obj);
        response.Createdfecha = createdAt;
        response.UpdateFecha = DateTime.Now;
        await _context.SaveChangesAsync();
        return response;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var objt = await _context.Valoraciones.FirstOrDefaultAsync(x => x.Id == id && x.Activo == true);
        if (objt == null) return false;
        objt.UpdateFecha = DateTime.UtcNow;
        objt.DeletedAt = DateTime.UtcNow;
        objt.Activo = false;

        await _context.SaveChangesAsync();
        return true;
    }
}