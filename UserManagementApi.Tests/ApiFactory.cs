using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using UserManagementApi.Middleware;

namespace UserManagementApi.Tests;

/// <summary>Levanta la API en memoria para probar el pipeline completo, middleware incluido.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ApiKey = "clave-de-prueba";

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ApiKey", ApiKey);
    }

    /// <summary>Cliente con la clave de API válida.</summary>
    public HttpClient CreateAuthenticatedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyAuthenticationMiddleware.HeaderName, ApiKey);
        return client;
    }
}

public static class HttpHelpers
{
    public static object ValidUser(
        string email = "ana@correo.com",
        string nombre = "Ana López",
        string? departamento = "Ventas",
        string fechaNacimiento = "1995-04-12") =>
        new { nombre, email, departamento, fechaNacimiento };

    public static Task<HttpResponseMessage> PostUserAsync(this HttpClient client, object body) =>
        client.PostAsJsonAsync("/api/users", body);
}
