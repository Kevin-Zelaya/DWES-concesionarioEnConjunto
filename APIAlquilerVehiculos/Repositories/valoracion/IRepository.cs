using APIAlquilerVehiculos.ratings.models;

namespace APIAlquilerVehiculos.ratings.repository;

public interface IRepository <T, TKey>
{
    public Task<List<Valoracion>> GetAllAsync<T>();
    
    public Task <T?> GetIdAsync(TKey id);
    
    public Task<T> CreateAsync(T obj);
    
    public Task <T?> UpdateAsync(T obj);
    
    public Task <bool> DeleteAsync(TKey id);
}