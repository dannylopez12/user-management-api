using Microsoft.AspNetCore.Mvc;
using UserManagementApi.Middleware;
using UserManagementApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();

// Devuelve los errores de validación como ProblemDetails con la lista de campos.
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Title = "Datos de usuario inválidos",
            Status = StatusCodes.Status400BadRequest,
            Instance = context.HttpContext.Request.Path,
        };
        return new BadRequestObjectResult(problem);
    };
});

var app = builder.Build();

// ---- Pipeline de middleware (el orden importa) ----
// 1. Errores: envuelve todo lo demás para capturar cualquier excepción.
app.UseMiddleware<ExceptionHandlingMiddleware>();
// 2. Logging: registra toda petición, incluidas las que se rechazan por autenticación.
app.UseMiddleware<RequestLoggingMiddleware>();
// 3. Autenticación: bloquea /api sin clave válida antes de llegar a los controladores.
app.UseMiddleware<ApiKeyAuthenticationMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "User Management API v1"));
}

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithName("Health");

app.Run();

// Expuesto para que las pruebas de integración puedan arrancar la API con WebApplicationFactory.
public partial class Program;
