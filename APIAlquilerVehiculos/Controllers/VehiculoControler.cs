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
public class VehiculosController(
    IVehiculoService service,
    IStorageService storage,
    ICache cache) : ControllerBase
{
    /// <summary>
    /// Obtiene todos los vehículos paginados
    /// </summary>
    [HttpGet]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [ProducesResponseType(typeof(VehiculosPaginaDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        CancellationToken ct = default,
        [FromQuery] int currentPage = 1,
        [FromQuery] int pageSize = 10)
    {
        // Versión actual de los listados. El servicio la borra cuando cambia algún vehículo
        var version = await cache.GetTAsync<string>(VehiculoCacheKeys.Version);
        if (version is null)
        {
            version = Guid.NewGuid().ToString("N");
            await cache.SetAsync(VehiculoCacheKeys.Version, version);
        }

        // 1. Buscamos la página en la caché
        var key = VehiculoCacheKeys.Pagina(version, currentPage, pageSize);
        var enCache = await cache.GetTAsync<VehiculosPaginaDto>(key);
        if (enCache is not null)
            return Ok(enCache);

        // 2. Si no está, la pedimos al servicio
        var result = await service.GetPaginatedVehiculosAsync(currentPage, pageSize, ct);
        if (result.IsFailure)
            return StatusCode((int)result.Error.StatusCode, result.Error);

        var pagina = new VehiculosPaginaDto(
            result.Value.items,
            result.Value.count,
            result.Value.totalPages,
            result.Value.HasPreviousPage,
            result.Value.HasNextPage);

        // 3. La guardamos para la próxima vez
        await cache.SetAsync(key, pagina, VehiculoCacheKeys.Duracion);

        return Ok(pagina);
    }

    /// <summary>
    /// Obtiene el catálogo de todos los vehiculos disponibles y el precio según las fechas
    /// </summary>
    [HttpGet("catalogo")]
    // [ValidateOficeHourAtrivute]
    [ProducesResponseType(typeof(List<VehiculoCatalogoResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCatalogo(
        [FromQuery] DateTime recogida,
        [FromQuery] CategoriaEnum? categoria = null,
        [FromQuery] DateTime? devolucion = null,
        [FromQuery] int pageSize = 10,
        [FromQuery] int currentPage = 1,
        CancellationToken ct = default)
    {
        var result = await service.GetCatalogosAsync(recogida, devolucion, categoria, ct, pageSize, currentPage);

        return result.IsSuccess
            ? Ok(new
            {
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalVehiculosDisponibles = result.Value.Item2,
                TarifaMasBaja = result.Value.Item1.Count == 0
                    ? 0
                    : result.Value.Item1.Min(v => v.PrecioDeAlquilerSegunfechas),
                TarifaEstimada = result.Value.Item1.Count == 0
                    ? 0
                    : result.Value.Item1.Average(v => v.PrecioDeAlquilerSegunfechas),
                result.Value.Item1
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
    public async Task<IActionResult> GetByMatricula(
        string matricula,
        [FromQuery] DateTime recogida,
        CancellationToken ct = default,
        [FromQuery] DateTime? devolucion = null)
    {
        var result = await service.GetByMatriculaAsync(matricula, recogida, ct, devolucion);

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
        // 1. Buscamos el vehículo en la caché
        var key = VehiculoCacheKeys.PorId(id);
        var enCache = await cache.GetTAsync<VehiculoResponseDto>(key);
        if (enCache is not null)
            return Ok(enCache);

        // 2. Si no está, lo pedimos al servicio
        var result = await service.GetByIdAsync(id, ct);
        if (result.IsFailure)
            return StatusCode((int)result.Error.StatusCode, result.Error);

        // 3. Lo guardamos para la próxima vez
        await cache.SetAsync(key, result.Value, VehiculoCacheKeys.Duracion);

        return Ok(result.Value);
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
    public async Task<IActionResult> Update(
        string id,
        [FromBody] VehiculoUpdateDto dto,
        CancellationToken ct = default)
    {
        var result = await service.UpdateAsync(id, dto, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }

    /// <summary>
    /// Actualiza el estado de un vehículo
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
    public async Task<IActionResult> AddImagen(
        [FromRoute] string id,
        [FromForm] IFormFile imagen,
        CancellationToken ct = default)
    {
        var imagenResult = await storage.SaveFileAsync(imagen, "imagenes");
        if (imagenResult.IsFailure)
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
    public async Task<IActionResult> DeleteImagen(
        [FromRoute] string id,
        [FromRoute] Guid imagen,
        CancellationToken ct = default)
    {
        var result = await service.BorrarImagen(id, imagen, ct);

        return result.IsSuccess
            ? Ok(result.Value)
            : StatusCode((int)result.Error.StatusCode, result.Error);
    }
}
