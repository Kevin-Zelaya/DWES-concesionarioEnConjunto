using System.Diagnostics.CodeAnalysis;
using APIAlquilerVehiculos.Dtos.Vehiculo;
using APIAlquilerVehiculos.Extensions.Atributos;
using APIAlquilerVehiculos.Models.Enums;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Vehiculo;
using APIAlquilerVehiculos.storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

namespace APIAlquilerVehiculos.Controllers;

[ApiController]
[Route("api/vehiculos")]
[ExcludeFromCodeCoverage]
public class VehiculosController(IVehiculoService service, IStorageService storage) : ControllerBase
{
    /// <summary>
    /// Obtiene todos los vehículos paginados
    /// </summary>
    [HttpGet]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [ProducesResponseType(typeof(List<VehiculoResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        CancellationToken ct = default,
        [FromQuery] int currentPage = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await service.GetPaginatedVehiculosAsync(
            currentPage,
            pageSize,
            ct);
        
        return result.IsSuccess
            ? Ok(new
            {
                Items = result.Value.items,
                Count = result.Value.count,
                TotalPages = result.Value.totalPages,
                HasPreviousPage = result.Value.HasPreviousPage,
                HasNextPage = result.Value.HasNextPage
            })
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }

    /// <summary>
    /// Obtiene el catálogo de todos los vehiculos disponibles y el precio según las fechas
    /// </summary>
    [HttpGet("catalogo")]
    // [ValidateOficeHourAtrivute]
    [ProducesResponseType(typeof(List<VehiculoCatalogoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCatalogo([FromQuery] DateTime recogida, [FromQuery] CategoriaEnum? categoria = null , [FromQuery] DateTime? devolucion = null, [FromQuery] int pageSize = 10, [FromQuery] int currentPage = 1, CancellationToken ct = default)
    {
        var result = await service.GetCatalogosAsync(recogida, devolucion, categoria, ct, pageSize, currentPage);
        
        return result.IsSuccess
            ? Ok(new{
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalVehiculosDisponibles = result.Value.Count,
                TarifaMasBaja = result.Value.Min(v => v.PrecioDeAlquilerSegunfechas),
                TarifaEstimada = result.Value.Average(v => v.PrecioDeAlquilerSegunfechas),
                result.Value
            })
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
    
    /// <summary>
    /// Obtiene un vehículo por matrícula
    /// </summary>
    [HttpGet("matricula/{matricula}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario},{Roles.Cliente}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByMatricula(string matricula,[FromQuery] DateTime recogida, CancellationToken ct = default,[FromQuery] DateTime? devolucion = null)
    {
        var result = await service.GetByMatriculaAsync(matricula, recogida,ct,devolucion);
        
        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }

    /// <summary>
    /// Obtiene un vehículo por id
    /// </summary>
    [HttpGet("{id}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(string id, CancellationToken ct = default)
    {
        var result = await service.GetByIdAsync(id, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
    
    
    /// <summary>
    /// Crea un vehículo
    /// </summary>
    [HttpPost]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] VehiculoCreateDto dto,
        CancellationToken ct = default)
    {
        var result = await service.CreateAsync(dto, ct);

        if (result.IsFailure)
            return StatusCode((int)result.Error.StatusCode, result.Error);

        return CreatedAtAction(
            nameof(GetById),
            new { id = result.Value.Id },
            result.Value);
    }

    /// <summary>
    /// Actualiza un vehículo
    /// </summary>
    [HttpPut("{id}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(string id, [FromBody] VehiculoUpdateDto dto, CancellationToken ct = default)
    {
        var result = await service.UpdateAsync(id, dto, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
    
    /// <summary>
    /// Actualiza un el estado de un vehículo
    /// </summary>
    [HttpPut("{id}/{estado}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        string id,
        EstadoEnum estado,
        [FromBody] VehiculoUpdateDto dto,
        CancellationToken ct = default)
    {
        var result = await service.UpdateEstado(id, estado, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }

    /// <summary>
    /// Elimina un vehículo
    /// </summary>
    [HttpDelete("{id}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct = default)
    {
        var result = await service.DeleteAsync(id, ct);

        return result.IsSuccess
            ? NoContent()
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
    
    /// <summary>
    /// Añade una imagen a un vehículo
    /// </summary>
    [HttpPut("{id}/imagenes")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddImagen([FromRoute]string id, [FromForm] IFormFile imagen, CancellationToken ct = default)
    {
        var imagenResult = await storage.SaveFileAsync(imagen, "imagenes");
        
        if(imagenResult.IsFailure)
            return StatusCode((int)imagenResult.Error.StatusCode, imagenResult.Error);
        
        var result = await service.AñadirImagen(id, imagenResult.Value, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
    
    /// <summary>
    /// Elimina una imagen de un vehículo
    /// </summary>
    [HttpDelete("{id}/imagenes/{imagen}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador}")]
    [ProducesResponseType(typeof(VehiculoResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteImagen([FromRoute]string id, [FromRoute] Guid imagen, CancellationToken ct = default)
    {
        var result = await service.BorrarImagen(id, imagen, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
}