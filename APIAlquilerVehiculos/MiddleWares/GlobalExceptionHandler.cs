using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
[ExcludeFromCodeCoverage]
public class GlobalExceptionHandler(
    RequestDelegate next,
    ILogger<GlobalExceptionHandler> _logger
)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n========== ERROR NO CONTROLADO ==========");
                Console.WriteLine(ex.ToString());
                Console.WriteLine("=========================================\n");
                Console.ResetColor();

                var errorId = Guid.NewGuid().ToString()[..8];

                _logger.LogError(ex, "Excepción no manejada. ErrorId: {ErrorId}", errorId);

                await HandleExceptionAsync(context, ex, errorId);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception, string errorId)
    {
        context.Response.ContentType = "application/json";

        var statusCode = exception switch
        {
            DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
            ArgumentException => StatusCodes.Status400BadRequest,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            TimeoutException => StatusCodes.Status408RequestTimeout,
            _ => StatusCodes.Status500InternalServerError
        };

        var message = exception switch
        {
            DbUpdateConcurrencyException => "El recurso ha sido modificado por otro usuario. Recarga los datos e inténtalo de nuevo.",
            ArgumentException arg => arg.Message,
            UnauthorizedAccessException => "No autorizado",
            TimeoutException => "Tiempo de espera agotado",
            _ => "Ha ocurrido un error interno"
        };

        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            errorId,
            status = (int)statusCode,
            message,
            timestamp = DateTime.UtcNow.ToString("o"),
            path = context.Request.Path,
            method = context.Request.Method
        };

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions));
    }
}

/// <summary>
/// Extensión para registrar el middleware de excepciones.
/// </summary>
public static class GlobalExceptionHandlerExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GlobalExceptionHandler>();
    }
}