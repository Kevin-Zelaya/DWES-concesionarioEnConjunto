
using System.Diagnostics.CodeAnalysis;
using APIAlquilerVehiculos.DTOs.Marcas;
using APIAlquilerVehiculos.Extensions.Atributos;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Marcas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace APIAlquilerVehiculos.Controllers;

/// <summary>
/// Controlador encargado de gestionar las operaciones relacionadas con las marcas.
/// </summary>
[ApiController]
[Route("api/marcas")]
[ExcludeFromCodeCoverage]
public class MarcaController(IMarcaService service) : ControllerBase
{
    private readonly IMarcaService _service = service;

    /// <summary>
    /// Obtiene todas las marcas activas.
    /// </summary>
    [HttpGet]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [SwaggerOperation(
        Summary = "Obtener todas las marcas",
        Description = "Devuelve el listado de todas las marcas activas."
    )]
    [SwaggerResponse(200, "Listado de marcas obtenido correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar las marcas.")]
    public async Task<IActionResult> GetAll(CancellationToken ct = default)
    {
        var resultado = await _service.GetAllAsync(ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return Ok(resultado.Value);
    }

    /// <summary>
    /// Obtiene las marcas de forma paginada.
    /// </summary>
    [HttpGet("paginated")]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [SwaggerOperation(
        Summary = "Obtener marcas paginadas",
        Description = "Devuelve las marcas activas organizadas por páginas."
    )]
    [SwaggerResponse(200, "Listado paginado obtenido correctamente.")]
    [SwaggerResponse(400, "Los parámetros de paginación no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar las marcas.")]
    public async Task<IActionResult> GetPaginated(
        [FromQuery, SwaggerParameter("Número de página.")] int pageNumber = 1,
        [FromQuery, SwaggerParameter("Cantidad de marcas por página.")] int pageSize = 10,
        CancellationToken ct = default)
    {
        var resultado = await _service.GetPaginatedMarcasAsync(pageNumber, pageSize, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return Ok(resultado.Value);
    }

    /// <summary>
    /// Obtiene una marca por su identificador.
    /// </summary>
    [HttpGet("{id:long}")]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [SwaggerOperation(
        Summary = "Obtener una marca por ID",
        Description = "Busca y devuelve una marca activa mediante su identificador."
    )]
    [SwaggerResponse(200, "Marca encontrada correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar las marcas.")]
    [SwaggerResponse(404, "No se ha encontrado la marca.")]
    public async Task<IActionResult> GetById(
        [SwaggerParameter("Identificador de la marca.")] long id,
        CancellationToken ct = default)
    {
        var resultado = await _service.GetByIdAsync(id, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return Ok(resultado.Value);
    }

    /// <summary>
    /// Obtiene una marca por su nombre.
    /// </summary>
    [HttpGet("nombre/{nombre}")]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
    [SwaggerOperation(
        Summary = "Obtener una marca por nombre",
        Description = "Busca y devuelve una marca activa mediante su nombre."
    )]
    [SwaggerResponse(200, "Marca encontrada correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar las marcas.")]
    [SwaggerResponse(404, "No se ha encontrado la marca.")]
    public async Task<IActionResult> GetByNombre(
        [SwaggerParameter("Nombre de la marca que se desea buscar.")] string nombre,
        CancellationToken ct = default)
    {
        var resultado = await _service.GetByNombreAsync(nombre, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return Ok(resultado.Value);
    }

    /// <summary>
    /// Crea una nueva marca.
    /// </summary>
    [HttpPost]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = Roles.Administrador)]
    [SwaggerOperation(
        Summary = "Crear una marca",
        Description = "Registra una nueva marca en el sistema."
    )]
    [SwaggerResponse(201, "Marca creada correctamente.")]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para crear marcas.")]
    [SwaggerResponse(409, "Ya existe una marca con esos datos.")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMarcaDto dto,
        CancellationToken ct = default)
    {
        var resultado = await _service.CreateAsync(dto, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return CreatedAtAction(
            nameof(GetById),
            new { id = resultado.Value.Id },
            resultado.Value);
    }

    /// <summary>
    /// Actualiza los datos de una marca existente.
    /// </summary>
    [HttpPut("{id:long}")]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = Roles.Administrador)]
    [SwaggerOperation(
        Summary = "Actualizar una marca",
        Description = "Modifica los datos de una marca existente."
    )]
    [SwaggerResponse(200, "Marca actualizada correctamente.")]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para actualizar marcas.")]
    [SwaggerResponse(404, "No se ha encontrado la marca.")]
    [SwaggerResponse(409, "Existe un conflicto al actualizar la marca.")]
    public async Task<IActionResult> Update(
        [SwaggerParameter("Identificador de la marca que se desea actualizar.")] long id,
        [FromBody] UpdateMarcaDto dto,
        CancellationToken ct = default)
    {
        var resultado = await _service.UpdateAsync(id, dto, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return Ok(resultado.Value);
    }

    /// <summary>
    /// Elimina lógicamente una marca.
    /// </summary>
    [HttpDelete("{id:long}")]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = Roles.Administrador)]
    [SwaggerOperation(
        Summary = "Eliminar una marca",
        Description = "Realiza la eliminación lógica de una marca, sin borrar físicamente su registro."
    )]
    [SwaggerResponse(204, "Marca eliminada correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para eliminar marcas.")]
    [SwaggerResponse(404, "No se ha encontrado la marca.")]
    public async Task<IActionResult> Delete(
        [SwaggerParameter("Identificador de la marca que se desea eliminar.")] long id,
        CancellationToken ct = default)
    {
        var resultado = await _service.DeleteAsync(id, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return NoContent();
    }
}
