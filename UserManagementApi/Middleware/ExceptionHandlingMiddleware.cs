using Microsoft.AspNetCore.Mvc;

namespace UserManagementApi.Middleware;

/// <summary>
/// Middleware de manejo de errores. Captura cualquier excepción no controlada y
/// devuelve un ProblemDetails, sin exponer trazas internas al cliente.
/// </summary>
public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error no controlado en {Method} {Path}",
                context.Request.Method, context.Request.Path);

            // Si la respuesta ya empezó a enviarse no se puede reescribir.
            if (context.Response.HasStarted) throw;

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Title = "Error interno del servidor",
                Detail = "Ocurrió un error inesperado al procesar la petición.",
                Status = StatusCodes.Status500InternalServerError,
                Instance = context.Request.Path,
            });
        }
    }
}
