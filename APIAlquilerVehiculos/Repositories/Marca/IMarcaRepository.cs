
using APIAlquilerVehiculos.Models;

namespace APIAlquilerVehiculos.Repositories.Marcas;

/// <summary>
/// Define la interfaz para el repositorio de marcas,
/// proporcionando métodos para realizar operaciones CRUD
/// y consultas específicas relacionadas con las marcas.
/// </summary>
public interface IMarcaRepository
{
    /// <summary>
    /// Obtiene todas las marcas activas almacenadas en la base de datos.
    /// </summary>
    /// <returns>
    /// Una lista con todas las marcas activas.
    /// </returns>
    Task<List<Marca>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Obtiene una marca mediante su identificador.
    /// </summary>
    /// <param name="id">Identificador de la marca que se desea buscar.</param>
    /// <returns>
    /// La marca encontrada o null si no existe.
    /// </returns>
    Task<Marca?> GetByIdAsync(long id, CancellationToken ct = default);

    /// <summary>
    /// Crea una nueva marca en la base de datos.
    /// </summary>
    /// <param name="obj">Objeto Marca con los datos que se desean guardar.</param>
    /// <returns>
    /// La marca creada con sus datos actualizados.
    /// </returns>
    Task<Marca> CreateAsync(Marca obj, CancellationToken ct = default);

    /// <summary>
    /// Actualiza los datos de una marca existente.
    /// </summary>
    /// <param name="obj">Objeto Marca con el identificador y los nuevos datos.</param>
    /// <returns>
    /// La marca actualizada o null si no se encuentra.
    /// </returns>
    Task<Marca?> UpdateAsync(Marca obj, CancellationToken ct = default);

    /// <summary>
    /// Elimina lógicamente una marca de la base de datos,
    /// estableciendo su estado como inactivo.
    /// </summary>
    /// <param name="id">Identificador de la marca que se desea eliminar.</param>
    /// <returns>
    /// true si la marca se ha eliminado correctamente;
    /// false si no se ha encontrado.
    /// </returns>
    Task<bool> DeleteAsync(long id, CancellationToken ct = default);

    /// <summary>
    /// Obtiene las marcas activas de forma paginada.
    /// </summary>
    /// <param name="pageNumber">Número de la página que se desea consultar.</param>
    /// <param name="pageSize">Cantidad de marcas que se mostrarán por página.</param>
    /// <returns>
    /// Una tupla con la lista de marcas de la página solicitada,
    /// el número total de registros, el total de páginas
    /// y dos indicadores que informan de la existencia de página anterior y siguiente.
    /// </returns>
    Task<(List<Marca> items, int count, int totalPages,
        bool HasPreviousPage, bool HasNextPage)>
        GetPaginatedMarcasAsync(int pageNumber, int pageSize, CancellationToken ct = default);

    /// <summary>
    /// Obtiene una marca mediante su nombre.
    /// </summary>
    /// <param name="nombre">Nombre de la marca que se desea buscar.</param>
    /// <returns>
    /// La marca encontrada o null si no existe.
    /// </returns>
    Task<Marca?> GetByNombreAsync(string nombre, CancellationToken ct = default);
}
