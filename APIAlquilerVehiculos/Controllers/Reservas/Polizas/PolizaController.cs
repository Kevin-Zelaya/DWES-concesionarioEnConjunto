using APIAlquilerVehiculos.Models.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using APIAlquilerVehiculos.Extensions.Atributos;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Controlador encargado de gestionar las pólizas.
/// </summary>
[ApiController]
[Route("api/polizas")]
[ExcludeFromCodeCoverage]
public class PolizaController(
    IPolizaService _service
) : ControllerBase
{
    // =========================================================
    // READ
    // =========================================================

    [HttpGet]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Obtener todas las pólizas",
        Description = "Devuelve el listado de todas las pólizas activas."
    )]
    [SwaggerResponse(200, "Listado de pólizas obtenido correctamente.", typeof(List<PolizaResponseDto>))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar las pólizas.")]
    public async Task<ActionResult<List<PolizaResponseDto>>> GetAll(
        CancellationToken ct = default)
    {
        var response = await _service.GetAllAsync(ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<List<PolizaResponseDto>>();
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Obtener una póliza por identificador",
        Description = "Devuelve los datos de una póliza a partir de su identificador."
    )]
    [SwaggerResponse(200, "Póliza encontrada correctamente.", typeof(PolizaResponseDto))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar esta póliza.")]
    [SwaggerResponse(404, "No se ha encontrado la póliza.")]
    public async Task<ActionResult<PolizaResponseDto>> GetById(
        [SwaggerParameter("Identificador de la póliza.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.GetByIdAsync(id, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<PolizaResponseDto>();
    }

    // =========================================================
    // CREATE
    // =========================================================

    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Crear una póliza",
        Description = "Registra una nueva póliza en el sistema."
    )]
    [SwaggerResponse(201, "Póliza creada correctamente.", typeof(PolizaResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para crear pólizas.")]
    [SwaggerResponse(409, "Ya existe una póliza con los datos proporcionados.")]
    public async Task<ActionResult<PolizaResponseDto>> Create(
        [FromBody] PolizaCreateRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.CreateAsync(request, ct);

        return response.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, response.Value)
            : response.Error.ToHttpResult<PolizaResponseDto>();
    }

    // =========================================================
    // UPDATE
    // =========================================================

    [HttpPut("{id:long}")]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Actualizar una póliza",
        Description = "Actualiza los datos de una póliza existente."
    )]
    [SwaggerResponse(200, "Póliza actualizada correctamente.", typeof(PolizaResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para actualizar pólizas.")]
    [SwaggerResponse(404, "No se ha encontrado la póliza.")]
    [SwaggerResponse(409, "No se ha podido actualizar la póliza por un conflicto.")]
    public async Task<ActionResult<PolizaResponseDto>> Update(
        [SwaggerParameter("Identificador de la póliza.")]
        long id,
        [FromBody] PolizaUpdateRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateAsync(id, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<PolizaResponseDto>();
    }

    // =========================================================
    // DELETE
    // =========================================================

    [HttpDelete("{id:long}")]
    [Authorize(Roles = Roles.Administrador)]
    [ValidateOficeHourAtrivute]
    [SwaggerOperation(
        Summary = "Desactivar una póliza",
        Description = "Realiza una baja lógica de una póliza mediante su identificador."
    )]
    [SwaggerResponse(204, "Póliza desactivada correctamente.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para desactivar pólizas.")]
    [SwaggerResponse(404, "No se ha encontrado la póliza.")]
    public async Task<ActionResult<bool>> Delete(
        [SwaggerParameter("Identificador de la póliza.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.DeleteAsync(id, ct);

        return response.IsSuccess
            ? NoContent()
            : response.Error.ToHttpResult<bool>();
    }
}