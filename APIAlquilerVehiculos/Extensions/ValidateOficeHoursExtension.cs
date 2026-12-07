using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace APIAlquilerVehiculos.Extensions;

/// <summary>
/// Filtro de acción que valida si la oficina está abierta antes de ejecutar la acción del controlador.
/// Si la oficina está cerrada, devuelve un resultado de error 400 (Bad Request)
/// con un mensaje indicando que la oficina está cerrada.
/// En caso de que no haya oficina registrada, devuelve un resultado de error 400 (Bad Request)
/// con un mensaje indicando que no hay ninguna oficina en este momento.
/// </summary>
public class ValidateOficeHoursExtension(IReservaRepository officeRepository) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        //Para acceder a los datos de la oficina
        var office = await officeRepository.GetOficinaById(1);
        
        // Validamos si la oficina existe
        if (office == null)
        {
            context.Result = new BadRequestObjectResult("No hay ninguna oficina en este momento");
            return;
        }

        // Validamos si la oficina está abierta
        if (!office.EstaDentroDelHorario(DateTime.Now))
        {
            context.Result = new BadRequestObjectResult("La oficina está cerrada");
            return;
        }

        // Si la oficina está abierta y existe, continuamos con la ejecución de la acción
        await next();
    }
}