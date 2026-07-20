using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace UserManagementApi.Middleware;

/// <summary>
/// Middleware de autenticación por clave de API. Exige la cabecera X-Api-Key en todo
/// lo que cuelga de /api. Las rutas públicas (raíz, salud, OpenAPI) quedan exentas.
/// </summary>
public sealed class ApiKeyAuthenticationMiddleware(
    RequestDelegate next,
    IConfiguration configuration,
    ILogger<ApiKeyAuthenticationMiddleware> logger)
{
    public const string HeaderName = "X-Api-Key";

    private readonly byte[] _expectedKey =
        Encoding.UTF8.GetBytes(configuration["ApiKey"]
            ?? throw new InvalidOperationException("Falta la configuración 'ApiKey'."));

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var provided) || !IsValid(provided!))
        {
            logger.LogWarning("Petición rechazada a {Path}: clave de API ausente o inválida", context.Request.Path);
            await WriteUnauthorizedAsync(context);
            return;
        }

        await next(context);
    }

    /// <summary>Comparación en tiempo constante: evita filtrar la clave por tiempos de respuesta.</summary>
    private bool IsValid(string provided)
    {
        var candidate = Encoding.UTF8.GetBytes(provided);
        return CryptographicOperations.FixedTimeEquals(candidate, _expectedKey);
    }

    private static Task WriteUnauthorizedAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Title = "No autorizado",
            Detail = $"Debe enviar una clave de API válida en la cabecera {HeaderName}.",
            Status = StatusCodes.Status401Unauthorized,
            Instance = context.Request.Path,
        });
    }
}
