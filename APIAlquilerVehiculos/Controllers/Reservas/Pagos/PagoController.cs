using APIAlquilerVehiculos.DTOs.Pagos;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.Services.Pagos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using APIAlquilerVehiculos.Extensions.Atributos;
using System.Diagnostics.CodeAnalysis;

namespace APIAlquilerVehiculos.Controllers.Pagos;

[ApiController]
[Route("api/pagos")]
[ExcludeFromCodeCoverage]
public class PagoController(
    IPagoCoordinador _pagoCoordinador
) : ControllerBase
{
    // =========================================================
    // CREATE
    // =========================================================

    [HttpPost("reserva/{id:long}")]
    // [ValidateOficeHourAtrivute]
    [Authorize(Roles = Roles.Cliente)]
    [SwaggerOperation(
        Summary = "Realizar un pago de una reserva",
        Description = "Procesa un intento de pago mediante tarjeta de crédito."
    )]
    [SwaggerResponse(201, "Intento de pago registrado correctamente.", typeof(PagoResponseDto))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para realizar este pago.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    [SwaggerResponse(409, "La reserva no se encuentra pendiente de pago.")]
    public async Task<ActionResult<PagoResponseDto>> CreatePago(
        [SwaggerParameter("Identificador de la reserva.")]
        long id,
        [FromBody] ProcesarPagoRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _pagoCoordinador.ProcesarPagoAsync(id, request, ct);

        return response.IsSuccess
            ? StatusCode(StatusCodes.Status201Created, response.Value)
            : response.Error.ToHttpResult<PagoResponseDto>();
    }
}
