using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Services.Commons;
using CSharpFunctionalExtensions;

namespace APIAlquilerVehiculos.Services.Vehiculo;

/// <summary>
/// Contrato de acciones crud de servicio de vehiculos
/// </summary>
public interface IVehiculoService : IService<VehiculoCreateDto, VehiculoUpdateDto, VehiculoResponseDto, string>
{
    /// <summary>
    /// Obtiene un vehículo por su matrícula.
    /// </summary>
    /// <param name="matricula">matrícula del vehículo a buscar</param>
    /// <param name="inicio"></param>
    /// <param name="ct"></param>
    /// <param name="final"></param>
    /// <returns> Devuelve el vehículo si se encuentra, de lo contrario null</returns>
    public Task<Result<VehiculoResponseDto, DomainError>> GetByMatriculaAsync(string matricula, DateTime inicio,
        CancellationToken ct = default, DateTime? final = null);

    /// <summary>
    /// Devuelve una paginacion de los vehixulos obtenidos en la base de datos
    /// </summary>
    /// <param name="pageNumber"> Número de páginas totales</param>
    /// <param name="pageSize"> Cantidad de elementos por página</param>
    /// <param name="ct"> Token de cancelacion</param>
    /// <returns> Retorna la página correspondent y una tuple con los datos de pagination </returns>
    public Task<Result<(List<VehiculoResponseDto> items, int count, int totalPages, bool HasPreviousPage, bool HasNextPage), DomainError>>
        GetPaginatedVehiculosAsync
        (int pageNumber, int pageSize, CancellationToken ct = default);
    
    /// <summary>
    /// Cambia el estado del vehículo al deseado
    /// </summary>
    /// <param name="id"></param>
    /// <param name="estadoEnum"></param>
    /// <returns></returns>
    public Task<Result<VehiculoResponseDto, DomainError>> UpdateEstado(string id, EstadoEnum estadoEnum, CancellationToken ct = default);
    
    /// <summary>
    /// Obtiene el catálogo de todos los vehiculos disponibles y el precio según las fechas
    /// </summary>
    /// <param name="inicio"> Fecha de inicio del periodo de alquiler </param>
    /// <param name="final"> Fecha de finalización del periodo de alquiler </param>
    /// <param name="categoria"> Categoría de los vehículos a incluir </param>
    /// <param name="ct"> Token de cancelación </param>
    /// <param name="pageSice"> Tamaño de la página </param>
    /// <param name="currentPage"> Página actual </param>
    /// <returns> Página del catálogo con los precios y el total de vehículos disponibles </returns>
    public Task<Result<(List<VehiculoCatalogoResponseDto>, int), DomainError>> GetCatalogosAsync(DateTime inicio, DateTime? final = null, CategoriaEnum? categoria = null, CancellationToken ct = default, int pageSice = 10, int currentPage = 1);

    /// <summary>
    /// Agrega una imagen a un vehículo específico.
    /// </summary>
    /// <param name="id"> ID del vehículo al que se desea agregar la imagen </param>
    /// <param name="imagen"> Ruta o URL de la imagen a agregar </param>
    /// <param name="ct"> Token de cancelación </param>
    /// <returns> Resultado con el ID de la imagen agregada o un error </returns>
    public Task<Result<VehiculoResponseDto, DomainError>> AñadirImagen(string id, string imagen, CancellationToken ct = default);

    /// <summary>
    /// Elimina una imagen de un vehículo específico.
    /// </summary>
    /// <param name="id"> ID del vehículo del que se desea eliminar la imagen </param>
    /// <param name="imagen"> Ruta o URL de la imagen a eliminar </param>
    /// <param name="ct"> Token de cancelación </param>
    /// <returns> Resultado con el ID de la imagen eliminada o un error </returns>
    public Task<Result<VehiculoResponseDto, DomainError>> BorrarImagen(string id, Guid imagen, CancellationToken ct = default);
}