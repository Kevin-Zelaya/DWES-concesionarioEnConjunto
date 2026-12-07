using APIAlquilerVehiculos.DTOs.Marcas;
using APIAlquilerVehiculos.Extensions.Atributos;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Marcas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APIAlquilerVehiculos.Controllers;

/// <summary>
/// Controlador encargado de gestionar las operaciones relacionadas con las marcas.
/// </summary>
[Route("api/marcas")]
[ApiController]
public class MarcaController(IMarcaService service) : ControllerBase
{
    /// <summary>
    /// Servicio encargado de gestionar la lógica de negocio de las marcas.
    /// </summary>
    private readonly IMarcaService _service = service;

    /// <summary>
    /// Obtiene todas las marcas activas.
    /// </summary>
    [HttpGet]
    [ValidateOficeHourAtrivute]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Mecanico},{Roles.Responsable},{Roles.Operario}")]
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
    public async Task<IActionResult> GetPaginated(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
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
    public async Task<IActionResult> GetById(long id, CancellationToken ct = default)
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
    public async Task<IActionResult> GetByNombre(string nombre, CancellationToken ct = default)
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
    [Authorize(Roles = $"{Roles.Administrador}")]
    public async Task<IActionResult> Create([FromBody] CreateMarcaDto dto, CancellationToken ct = default)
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
    [Authorize(Roles = $"{Roles.Administrador}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateMarcaDto dto, CancellationToken ct = default)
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
    [Authorize(Roles = $"{Roles.Administrador}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct = default)
    {
        var resultado = await _service.DeleteAsync(id, ct);

        if (resultado.IsFailure)
            return StatusCode((int)resultado.Error.StatusCode, resultado.Error.Message);

        return NoContent();
    }
}