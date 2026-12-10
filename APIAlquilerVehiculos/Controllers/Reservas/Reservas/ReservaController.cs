using System.Diagnostics.CodeAnalysis;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using APIAlquilerVehiculos.Models.Reservas;
using APIAlquilerVehiculos.Models.Usuarios;
using APIAlquilerVehiculos.storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using Swashbuckle.AspNetCore.Annotations;

[ApiController]
[Route("api/reservas")]
[ExcludeFromCodeCoverage]
public class ReservaController(
    IReservaService _service
) : ControllerBase
{
    // =========================================================
    // CREATE
    // =========================================================

    [HttpPost]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Crear una reserva",
        Description = "Crea una nueva reserva."
    )]
    [SwaggerResponse(201, "Reserva creada correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para crear reservas.")]
    [SwaggerResponse(409, "Conflicto al crear la reserva.")]
    public async Task<ActionResult<Reserva>> CreateReserva(
        [FromBody] ReservaCreateRequestDto reserva,
        CancellationToken ct = default)
    {
        // Busca el id que se guarda como subject del usuario, si no lo tiene retorna un unauthorize
        if (!long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            return Unauthorized();
        
        var response = await _service.CreateReservaAsync(reserva, userId, ct);

        return response.IsSuccess
            ? CreatedAtRoute(
                "GetReservaByCodigoReferencia",
                new { codigo = response.Value.CodigoRefencia },
                response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }
    [HttpPost("categoria")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Crear una reserva",
        Description = "Crea una nueva reserva."
    )]
    [SwaggerResponse(201, "Reserva creada correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para crear reservas.")]
    [SwaggerResponse(409, "Conflicto al crear la reserva.")]
    public async Task<ActionResult<Reserva>> CreateReservaByCategoria(
        [FromBody] ReservaCreateByCategoryRequestDto reserva,
        CancellationToken ct = default)
    {
        // Busca el id que se guarda como subject del usuario, si no lo tiene retorna un unauthorize
        if (!long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            return Unauthorized();
        
        var response = await _service.CreateReservaAsync(reserva, userId, ct);

        return response.IsSuccess
            ? CreatedAtRoute(
                "GetReservaByCodigoReferencia",
                new { codigo = response.Value.CodigoRefencia },
                response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    // =========================================================
    // READ
    // =========================================================

    [HttpGet("{id:long}")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Obtener una reserva por ID",
        Description = "Devuelve los datos de una reserva identificada por su ID."
    )]
    [SwaggerResponse(200, "Reserva encontrada.", typeof(Reserva))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar esta reserva.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    public async Task<ActionResult<Reserva>> GetReservaById(
        [SwaggerParameter("Identificador de la reserva.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.GetReservaByIdAsync(id, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpGet("codigo/{codigo}", Name = "GetReservaByCodigoReferencia")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Obtener una reserva por código de referencia",
        Description = "Devuelve los datos de una reserva mediante su código de referencia."
    )]
    [SwaggerResponse(200, "Reserva encontrada.", typeof(Reserva))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar esta reserva.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    public async Task<ActionResult<Reserva>> GetReservaByCodigoReferencia(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        CancellationToken ct = default)
    {
        var response = await _service.GetReservaByCodigoReferenciaAsync(codigo, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpGet("all")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Administrador},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Obtener todas las reservas",
        Description = "Devuelve el listado completo de reservas."
    )]
    [SwaggerResponse(200, "Listado de reservas obtenido correctamente.", typeof(List<Reserva>))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar todas las reservas.")]
    public async Task<ActionResult<List<Reserva>>> GetAllReservas(
        CancellationToken ct = default)
    {
        var response = await _service.GetAllReservasAsync(ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<List<Reserva>>();
    }

    // =========================================================
    // PAGINATION
    // =========================================================

    [HttpGet]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Mecanico},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Obtener reservas paginadas",
        Description = "Devuelve una página de reservas según el número de página y el tamaño solicitado."
    )]
    [SwaggerResponse(200, "Página obtenida correctamente.", typeof(PaginatedResouce<Reserva>))]
    [SwaggerResponse(400, "El número de página o el tamaño son inválidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar las reservas.")]
    public async Task<ActionResult<PaginatedResouce<Reserva>>> GetPaginatedReservas(
        [FromQuery, SwaggerParameter("Número de página (mínimo 1).")]
        int pageNumber = 1,

        [FromQuery, SwaggerParameter("Cantidad de elementos por página (mínimo 1).")]
        int pageSize = 5,

        CancellationToken ct = default)
    {
        Log.Information(
            "PageNumber: {PageNumber}, PageSize: {PageSize}",
            pageNumber, pageSize);

        if (pageNumber < 1 || pageSize < 1)
            return BadRequest("La página y el tamaño deben ser mayores que 0.");

        var response = await _service.GetPaginatedReservasAsync(pageNumber, pageSize, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<PaginatedResouce<Reserva>>();
    }

    [HttpGet("cliente/{id:long}")]
    [Authorize(Roles = $"{Roles.Cliente},{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Obtener reservas de un cliente",
        Description = "Devuelve las reservas de un cliente de forma paginada."
    )]
    [SwaggerResponse(200, "Reservas del cliente obtenidas correctamente.", typeof(PaginatedResouce<Reserva>))]
    [SwaggerResponse(400, "El número de página o el tamaño son inválidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar estas reservas.")]
    public async Task<ActionResult<PaginatedResouce<Reserva>>> GetPaginatedReservasByCustomerId(
        [SwaggerParameter("Identificador del cliente.")]
        long id,

        [FromQuery, SwaggerParameter("Número de página (mínimo 1).")]
        int pageNumber = 1,

        [FromQuery, SwaggerParameter("Cantidad de elementos por página (mínimo 1).")]
        int pageSize = 5,

        CancellationToken ct = default)
    {
        if (pageNumber < 1 || pageSize < 1)
            return BadRequest("La página y el tamaño deben ser mayores que 0.");

        var response = await _service.GetPaginatedReservasByCustomerIdAsync(
            id, pageNumber, pageSize, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<PaginatedResouce<Reserva>>();
    }

    [HttpGet("trabajador/{id:long}")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Mecanico},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Obtener reservas de un trabajador",
        Description = "Devuelve las reservas asignadas a un trabajador de forma paginada."
    )]
    [SwaggerResponse(200, "Reservas del trabajador obtenidas correctamente.", typeof(PaginatedResouce<Reserva>))]
    [SwaggerResponse(400, "El número de página o el tamaño son inválidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar estas reservas.")]
    public async Task<ActionResult<PaginatedResouce<Reserva>>> GetPaginatedReservasByEmployeeId(
        [SwaggerParameter("Identificador del trabajador.")]
        long id,

        [FromQuery, SwaggerParameter("Número de página (mínimo 1).")]
        int pageNumber = 1,

        [FromQuery, SwaggerParameter("Cantidad de elementos por página (mínimo 1).")]
        int pageSize = 5,

        CancellationToken ct = default)
    {
        if (pageNumber < 1 || pageSize < 1)
            return BadRequest("La página y el tamaño deben ser mayores que 0.");

        var response = await _service.GetPaginatedReservasByEmployeeIdAsync(
            id, pageNumber, pageSize, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<PaginatedResouce<Reserva>>();
    }

    [HttpGet("me")]
    [Authorize(Roles = $"{Roles.Cliente}")]
    [SwaggerOperation(
        Summary = "Obtener mis reservas",
        Description = "Devuelve las reservas del cliente autenticado de forma paginada."
    )]
    [SwaggerResponse(200, "Reservas del cliente obtenidas correctamente.", typeof(PaginatedResouce<Reserva>))]
    [SwaggerResponse(400, "El número de página o el tamaño son inválidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar estas reservas.")]
    public async Task<ActionResult<PaginatedResouce<Reserva>>> GetPaginatedReservasByMe(
        [FromQuery, SwaggerParameter("Número de página (mínimo 1).")]
        int pageNumber = 1,

        [FromQuery, SwaggerParameter("Cantidad de elementos por página (mínimo 1).")]
        int pageSize = 5,

        CancellationToken ct = default)
    {
        // Busca el id que se guarda como subject del usuario, si no lo tiene retorna un unauthorize
        if (!long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return Unauthorized();

        if (pageNumber < 1 || pageSize < 1)
            return BadRequest("La página y el tamaño deben ser mayores que 0.");

        var response = await _service.GetPaginatedReservasByUserIdAsync(
            id, pageNumber, pageSize, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<PaginatedResouce<Reserva>>();
    }
    
    /// <summary>
    /// Descarga la factura PDF de una reserva del cliente autenticado mediante su código de referencia.
    /// </summary>
    /// <param name="codigo">Código de referencia de la reserva.</param>
    /// <param name="ct">Token de cancelación de la operación.</param>
    /// <returns>Archivo PDF de la factura solicitada.</returns>
    [HttpGet("me/reserva/{codigo}/factura")]
    [Authorize(Roles = $"{Roles.Cliente}")]
    [SwaggerOperation(
        Summary = "Descargar factura de una reserva",
        Description = "Devuelve el archivo PDF de la factura asociada a una reserva perteneciente al cliente autenticado."
    )]
    [SwaggerResponse(200, "Factura descargada correctamente.", typeof(FileContentResult))]
    [SwaggerResponse(400, "El código de referencia no es válido.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar esta factura.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva o su factura.")]
    public async Task<IActionResult> GetFacturaByCodigoDeReferencia(
        string codigo,
        CancellationToken ct = default)
    {
        // Obtiene el identificador del usuario almacenado en el claim Subject del JWT.
        if (!long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return Unauthorized();

        var response = await _service.GetFacturaByCodigo(id, codigo, ct);

        if (response.IsSuccess)
            return File(response.Value, "application/pdf", $"Factura-{codigo}.pdf");

        return (IActionResult)response.Error.ToHttpResult<byte[]>().Result!;
    }

    [HttpGet("me/{id:long}")]
    [Authorize(Roles = Roles.Cliente)]
    [SwaggerOperation(
        Summary = "Obtener mi reserva por ID",
        Description = "Devuelve una reserva del cliente autenticado mediante su identificador. Solo permite consultar reservas que pertenecen al cliente."
    )]
    [SwaggerResponse(200, "Reserva encontrada.", typeof(Reserva))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar esta reserva.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    public async Task<ActionResult<Reserva>> GetReservaByIdForMe(
        [SwaggerParameter("Identificador de la reserva.")]
        long id,
        CancellationToken ct = default)
    {
        // Busca el id que se guarda como subject del usuario, si no lo tiene retorna un unauthorize
        if (!long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            return Unauthorized();
        var response = await _service.GetReservaByIdForMeAsync(userId, id, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpGet("me/codigo/{codigo}", Name = "GetReservaByCodigoReferenciaForMe")]
    [Authorize(Roles = Roles.Cliente)]
    [SwaggerOperation(
        Summary = "Obtener mi reserva por código de referencia",
        Description = "Devuelve una reserva del cliente autenticado mediante su código de referencia. Solo permite consultar reservas que pertenecen al cliente."
    )]
    [SwaggerResponse(200, "Reserva encontrada.", typeof(Reserva))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para consultar esta reserva.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    public async Task<ActionResult<Reserva>> GetReservaByCodigoReferenciaForMe(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        CancellationToken ct = default)
    {
        // Busca el id que se guarda como subject del usuario, si no lo tiene retorna un unauthorize
        if (!long.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            return Unauthorized();
        var response = await _service.GetReservaByCodigoReferenciaForMeAsync(userId, codigo, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }
    
    // =========================================================
    // UPDATE
    // =========================================================

    [HttpPatch("{codigo}/nota")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable},{Roles.Administrador}")]
    [SwaggerOperation(
        Summary = "Actualizar las notas de una reserva",
        Description = "Modifica las notas de una reserva."
    )]
    [SwaggerResponse(200, "Notas actualizadas correctamente.", typeof(Reserva))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para modificar las notas.")]
    [SwaggerResponse(404, "Reserva no encontrada.")]
    public async Task<ActionResult<Reserva>> UpdateNota(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        [FromBody] ReservaUpdateNotaRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateNotaAsync(codigo, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpPatch("{codigo}/fechas")]
    [Authorize(Roles = $"{Roles.Cliente},{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Actualizar las fechas de una reserva",
        Description = "Modifica las fechas de recogida y devolución de una reserva."
    )]
    [SwaggerResponse(200, "Fechas actualizadas correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "Las fechas proporcionadas no son válidas.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para modificar estas fechas.")]
    [SwaggerResponse(404, "Reserva no encontrada.")]
    public async Task<ActionResult<Reserva>> UpdateFechas(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        [FromBody] ReservaUpdateFechaRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateFechasAsync(codigo, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpPatch("{codigo}/estado")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Actualizar el estado de una reserva",
        Description = "Modifica el estado de una reserva."
    )]
    [SwaggerResponse(200, "Estado actualizado correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "El estado proporcionado no es válido.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para modificar el estado.")]
    [SwaggerResponse(404, "Reserva no encontrada.")]
    public async Task<ActionResult<Reserva>> UpdateStatus(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        [FromBody] ReservaUpdateStatusRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateStatusAsync(codigo, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpPatch("{codigo}/vehiculo")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Actualizar el vehículo de una reserva",
        Description = "Modifica el vehículo asignado a una reserva."
    )]
    [SwaggerResponse(200, "Vehículo actualizado correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "Los datos proporcionados no son válidos.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para modificar el vehículo.")]
    [SwaggerResponse(404, "Reserva o vehículo no encontrados.")]
    [SwaggerResponse(409, "El vehículo no está disponible para las fechas de la reserva.")]
    public async Task<ActionResult<Reserva>> UpdateVehicle(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        [FromBody] ReservaUpdateVehicleRequestDto request,
        CancellationToken ct = default)
    {
        var response = await _service.UpdateVehicleAsync(codigo, request, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpPatch("{codigo}/recogida")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Confirmar la recogida de una reserva",
        Description = "Confirma la recogida del vehículo y actualiza el estado de la reserva a EnCurso y el del vehículo a EnAlquiler."
    )]
    [SwaggerResponse(200, "Recogida confirmada correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "La reserva no se encuentra en un estado válido para confirmar la recogida.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para confirmar la recogida.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    [SwaggerResponse(409, "Conflicto al confirmar la recogida.")]
    public async Task<ActionResult<Reserva>> ConfirmarRecogida(string codigo, CancellationToken ct = default)
    {
        var response = await _service.ConfirmarRecogidaAsync(codigo, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }

    [HttpPatch("{codigo}/devolucion")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Confirmar la devolución de una reserva",
        Description = "Confirma la devolución del vehículo, actualiza el estado de la reserva a Finalizada y establece el estado del vehículo según las reservas activas existentes."
    )]
    [SwaggerResponse(200, "Devolución confirmada correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "La reserva no se encuentra en un estado válido para confirmar la devolución.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para confirmar la devolución.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    [SwaggerResponse(409, "Conflicto al confirmar la devolución.")]
    public async Task<ActionResult<Reserva>> ConfirmarDevolucion(string codigo, CancellationToken ct = default)
    {
        var response = await _service.ConfirmarDevolucionAsync(codigo, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }
    
    [HttpDelete("{codigo}/cancelar")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Cancelar una reserva confirmada",
        Description = "Cancela una reserva confirmada y actualiza el estado del vehículo según corresponda."
    )]
    [SwaggerResponse(200, "Reserva cancelada correctamente.", typeof(Reserva))]
    [SwaggerResponse(400, "La reserva no se encuentra en un estado válido para ser cancelada.")]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para cancelar esta reserva.")]
    [SwaggerResponse(404, "No se ha encontrado la reserva.")]
    [SwaggerResponse(409, "Conflicto al cancelar la reserva.")]
    public async Task<ActionResult<Reserva>> CancelarReservaConfirmada(
        [SwaggerParameter("Código de referencia de la reserva.")]
        string codigo,
        CancellationToken ct = default)
    {
        var response = await _service.CancelarReservaAsync(codigo, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<Reserva>();
    }



    // =========================================================
    // EXISTS
    // =========================================================

    [HttpGet("{id:long}/exists")]
    [Authorize(Roles = $"{Roles.Operario},{Roles.Mecanico},{Roles.Responsable}")]
    [SwaggerOperation(
        Summary = "Comprobar si existe una reserva",
        Description = "Comprueba si existe una reserva mediante su identificador."
    )]
    [SwaggerResponse(200, "Comprobación realizada correctamente.", typeof(bool))]
    [SwaggerResponse(401, "No autenticado.")]
    [SwaggerResponse(403, "No tienes permisos para realizar esta comprobación.")]
    public async Task<ActionResult<bool>> Exists(
        [SwaggerParameter("Identificador de la reserva.")]
        long id,
        CancellationToken ct = default)
    {
        var response = await _service.ExistsAsync(id, ct);

        return response.IsSuccess
            ? Ok(response.Value)
            : response.Error.ToHttpResult<bool>();
    }
}
