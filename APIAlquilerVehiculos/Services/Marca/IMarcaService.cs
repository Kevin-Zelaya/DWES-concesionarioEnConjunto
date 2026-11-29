using System.ComponentModel;
using APIAlquilerVehiculos.DTOs.Marcas;
using APIAlquilerVehiculos.Errors.Common;
using APIAlquilerVehiculos.Extensions;
using CSharpFunctionalExtensions;

namespace APIAlquilerVehiculos.Services.Marcas;

public interface IMarcaService
{
    Task<Result<List<MarcaDto>, DomainError>> GetAllAsync(CancellationToken ct = default);

    Task<Result<PaginatedResouce<MarcaDto>, DomainError>>GetPaginatedMarcasAsync(int pageNumber,int pageSize, CancellationToken ct = default);

    Task<Result<MarcaDto, DomainError>> GetByIdAsync(long id, CancellationToken ct = default);

    Task<Result<MarcaDto, DomainError>> GetByNombreAsync(string nombre, CancellationToken ct = default);

    Task<Result<MarcaDto, DomainError>> CreateAsync(CreateMarcaDto dto, CancellationToken ct = default);

    Task<Result<MarcaDto, DomainError>> UpdateAsync(long id,UpdateMarcaDto dto, CancellationToken ct = default);

    Task<Result<bool, DomainError>> DeleteAsync(long id, CancellationToken ct = default);
}