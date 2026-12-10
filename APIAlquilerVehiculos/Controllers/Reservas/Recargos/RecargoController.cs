using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using APIAlquilerVehiculos.Extensions.Atributos;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Controlador encargado de gestionar los recargos.
/// </summary>
[ApiController]
[Route("api/recargos")]
[ExcludeFromCodeCoverage]
public class RecargoController(
    IRecargoService _service
) : ControllerBase
{
    // =========================================================
    // READ
    // =========================================================

    [HttpGet]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Obtener todos los recargos",
        Description = "Devuelve el listado de todos los recargos activos."
    )]
    [SwaggerResponse(200, "Listado de recargos obtenido correctamente.", typeof(List<RecargoResponseDto>))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar los recargos.")]
    public async Task<ActionResult<List<RecargoResponseDto>>> GetAll(
        CancellationToken ct = default)
    {
        var response = await _service.GetAllAsync(ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<List<RecargoResponseDto>>();
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Obtener un recargo por identificador",
        Description = "Devuelve los datos de un recargo a partir de su identificador."
    )]
    [SwaggerResponse(200, "Recargo encontrado correctamente.", typeof(RecargoResponseDto))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar este recargo.")]
    [SwaggerResponse(404, "No se ha encontrado el recargo.")]
    public async Task<ActionResult<RecargoResponseDto>> GetById(
        [SwaggerParameter("Identificador del recargo.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.GetByIdAsync(id, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<RecargoResponseDto>();
    }

    // =========================================================
    // CREATE
    // =========================================================

    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Crear un recargo",
        Description = "Registra un nuevo recargo en el sistema."
    )]
    [SwaggerResponse(201, "Recargo creado correctamente.", typeof(RecargoResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para crear recargos.")]
    [SwaggerResponse(409, "Ya existe un recargo con los datos proporcionados.")]
    public async Task<ActionResult<RecargoResponseDto>> Create(
        [FromBody] RecargoCreateRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.CreateAsync(request, ct);

        return response.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, response.Value)
            : response.Error.ToHttpResult<RecargoResponseDto>();
    }

    // =========================================================
    // UPDATE
    // =========================================================

    [HttpPut("{id:long}")]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Actualizar un recargo",
        Description = "Actualiza los datos de un recargo existente."
    )]
    [SwaggerResponse(200, "Recargo actualizado correctamente.", typeof(RecargoResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para actualizar recargos.")]
    [SwaggerResponse(404, "No se ha encontrado el recargo.")]
    [SwaggerResponse(409, "No se ha podido actualizar el recargo por un conflicto.")]
    public async Task<ActionResult<RecargoResponseDto>> Update(
        [SwaggerParameter("Identificador del recargo.")]
        long id,
        [FromBody] RecargoUpdateRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateAsync(id, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<RecargoResponseDto>();
    }

    // =========================================================
    // DELETE
    // =========================================================

    [HttpDelete("{id:long}")]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Desactivar un recargo",
        Description = "Realiza una baja lógica de un recargo mediante su identificador."
    )]
    [SwaggerResponse(204, "Recargo desactivado correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para desactivar recargos.")]
    [SwaggerResponse(404, "No se ha encontrado el recargo.")]
    public async Task<ActionResult<bool>> Delete(
        [SwaggerParameter("Identificador del recargo.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.DeleteAsync(id, ct);

        return response.IsSuccess
            ? NoContent()
            : response.Error.ToHttpResult<bool>();
    }
}