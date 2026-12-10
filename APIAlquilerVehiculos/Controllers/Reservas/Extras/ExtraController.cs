using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using APIAlquilerVehiculos.Extensions.Atributos;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Controlador encargado de gestionar los extras.
/// </summary>
[ApiController]
[Route("api/extras")]
[ExcludeFromCodeCoverage]
public class ExtraController(
    IExtraService _service
) : ControllerBase
{
    // =========================================================
    // READ
    // =========================================================

    [HttpGet]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Obtener todos los extras",
        Description = "Devuelve el listado de todos los extras activos."
    )]
    [SwaggerResponse(200, "Listado de extras obtenido correctamente.", typeof(List<ExtraResponseDto>))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar los extras.")]
    public async Task<ActionResult<List<ExtraResponseDto>>> GetAll(
        CancellationToken ct = default)
    {
        var response = await _service.GetAllAsync(ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<List<ExtraResponseDto>>();
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Obtener un extra por identificador",
        Description = "Devuelve los datos de un extra a partir de su identificador."
    )]
    [SwaggerResponse(200, "Extra encontrado correctamente.", typeof(ExtraResponseDto))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar este extra.")]
    [SwaggerResponse(404, "No se ha encontrado el extra.")]
    public async Task<ActionResult<ExtraResponseDto>> GetById(
        [SwaggerParameter("Identificador del extra.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.GetByIdAsync(id, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<ExtraResponseDto>();
    }

    // =========================================================
    // CREATE
    // =========================================================

    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Crear un extra",
        Description = "Registra un nuevo extra en el sistema."
    )]
    [SwaggerResponse(201, "Extra creado correctamente.", typeof(ExtraResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para crear extras.")]
    [SwaggerResponse(409, "Ya existe un extra con los datos proporcionados.")]
    public async Task<ActionResult<ExtraResponseDto>> Create(
        [FromBody] ExtraCreateRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.CreateAsync(request, ct);

        return response.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, response.Value)
            : response.Error.ToHttpResult<ExtraResponseDto>();
    }

    // =========================================================
    // UPDATE
    // =========================================================

    [HttpPut("{id:long}")]
    [Authorize(Roles = Roles.Administrador)]
    [SwaggerOperation(
        Summary = "Actualizar un extra",
        Description = "Actualiza los datos de un extra existente."
    )]
    [SwaggerResponse(200, "Extra actualizado correctamente.", typeof(ExtraResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para actualizar extras.")]
    [SwaggerResponse(404, "No se ha encontrado el extra.")]
    [SwaggerResponse(409, "No se ha podido actualizar el extra por un conflicto.")]
    public async Task<ActionResult<ExtraResponseDto>> Update(
        [SwaggerParameter("Identificador del extra.")]
        long id,
        [FromBody] ExtraUpdateRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateAsync(id, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<ExtraResponseDto>();
    }

    // =========================================================
    // DELETE
    // =========================================================

    [HttpDelete("{id:long}")]
    [Authorize(Roles = Roles.Administrador)]
    [SwaggerOperation(
        Summary = "Desactivar un extra",
        Description = "Realiza una baja lógica de un extra mediante su identificador."
    )]
    [SwaggerResponse(204, "Extra desactivado correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para desactivar extras.")]
    [SwaggerResponse(404, "No se ha encontrado el extra.")]
    public async Task<ActionResult<bool>> Delete(
        [SwaggerParameter("Identificador del extra.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.DeleteAsync(id, ct);

        return response.IsSuccess
            ? NoContent()
            : response.Error.ToHttpResult<bool>();
    }
}