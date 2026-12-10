
using System.Diagnostics.CodeAnalysis;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Cassandra.Estadisticas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace APIAlquilerVehiculos.Controllers;

/// <summary>
/// Controlador encargado de consultar las estadísticas de gestión de la flota.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[Authorize]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Responsable}")]
[ExcludeFromCodeCoverage]
public class EstadisticasController(IEstadisticasService service) : ControllerBase
{
    /// <summary>
    /// Obtiene las reservas agrupadas por modelo.
    /// Si no se indica un mes, consulta todos los meses disponibles desde enero de 2026.
    /// </summary>
    [HttpGet("modelos")]
    public async Task<IActionResult> ObtenerModelos()
    {
        var resultado = await service.ObtenerEstadisticasModelosAsync();

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene las reservas agrupadas por modelo para un mes.
    /// </summary>
    [HttpGet("modelos/{anio:int}/{mes:int}")]
    public async Task<IActionResult> ObtenerModelos(int anio, int mes)
    {
        if (anio < 1 || anio > 9999)
            return BadRequest(new { mensaje = "El año no es válido." });

        if (mes < 1 || mes > 12)
            return BadRequest(new { mensaje = "El mes debe estar entre 1 y 12." });

        var resultado = await service.ObtenerEstadisticasModelosAsync(
            new DateOnly(anio, mes, 1));

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene las contrataciones de pólizas.
    /// Si no se indica un mes, consulta todos los meses disponibles desde enero de 2026.
    /// </summary>
    [HttpGet("polizas")]
    public async Task<IActionResult> ObtenerPolizas()
    {
        var resultado = await service.ObtenerEstadisticasPolizasAsync();

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene las contrataciones de pólizas para un mes.
    /// </summary>
    [HttpGet("polizas/{anio:int}/{mes:int}")]
    public async Task<IActionResult> ObtenerPolizas(int anio, int mes)
    {
        if (anio < 1 || anio > 9999)
            return BadRequest(new { mensaje = "El año no es válido." });

        if (mes < 1 || mes > 12)
            return BadRequest(new { mensaje = "El mes debe estar entre 1 y 12." });

        var resultado = await service.ObtenerEstadisticasPolizasAsync(
            new DateOnly(anio, mes, 1));

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene los alquileres agrupados por categoría.
    /// Si no se indica un mes, consulta todos los meses disponibles desde enero de 2026.
    /// </summary>
    [HttpGet("categorias")]
    public async Task<IActionResult> ObtenerCategorias()
    {
        var resultado = await service.ObtenerEstadisticasCategoriasAsync();

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene los alquileres agrupados por categoría para un mes.
    /// </summary>
    [HttpGet("categorias/{anio:int}/{mes:int}")]
    public async Task<IActionResult> ObtenerCategorias(int anio, int mes)
    {
        if (anio < 1 || anio > 9999)
            return BadRequest(new { mensaje = "El año no es válido." });

        if (mes < 1 || mes > 12)
            return BadRequest(new { mensaje = "El mes debe estar entre 1 y 12." });

        var resultado = await service.ObtenerEstadisticasCategoriasAsync(
            new DateOnly(anio, mes, 1));

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene la ocupación diaria de la flota.
    /// Si no se indica un mes, consulta todos los meses disponibles desde enero de 2026.
    /// </summary>
    [HttpGet("ocupacion")]
    public async Task<IActionResult> ObtenerOcupacion()
    {
        var resultado = await service.ObtenerEstadisticasOcupacionAsync();

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene la ocupación diaria de la flota para un mes.
    /// </summary>
    [HttpGet("ocupacion/{anio:int}/{mes:int}")]
    public async Task<IActionResult> ObtenerOcupacion(int anio, int mes)
    {
        if (anio < 1 || anio > 9999)
            return BadRequest(new { mensaje = "El año no es válido." });

        if (mes < 1 || mes > 12)
            return BadRequest(new { mensaje = "El mes debe estar entre 1 y 12." });

        var resultado = await service.ObtenerEstadisticasOcupacionAsync(
            new DateOnly(anio, mes, 1));

        return Ok(resultado);
    }
}
