using System.Net;
using UserManagementApi.Middleware;

namespace UserManagementApi.Tests;

/// <summary>Middleware de autenticación y de logging.</summary>
public class MiddlewareTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Sin_clave_de_API_la_peticion_se_rechaza_con_401()
    {
        var response = await factory.CreateClient().GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Con_una_clave_incorrecta_la_peticion_se_rechaza_con_401()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyAuthenticationMiddleware.HeaderName, "clave-equivocada");

        var response = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Con_la_clave_correcta_la_peticion_pasa()
    {
        var response = await factory.CreateAuthenticatedClient().GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task El_endpoint_de_salud_es_publico()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task La_respuesta_incluye_el_id_de_correlacion()
    {
        var response = await factory.CreateAuthenticatedClient().GetAsync("/api/users");

        Assert.True(response.Headers.Contains(RequestLoggingMiddleware.CorrelationHeader));
        Assert.NotEmpty(response.Headers.GetValues(RequestLoggingMiddleware.CorrelationHeader).First());
    }

    [Fact]
    public async Task El_id_de_correlacion_enviado_por_el_cliente_se_respeta()
    {
        var client = factory.CreateAuthenticatedClient();
        client.DefaultRequestHeaders.Add(RequestLoggingMiddleware.CorrelationHeader, "traza-123");

        var response = await client.GetAsync("/api/users");

        Assert.Equal("traza-123",
            response.Headers.GetValues(RequestLoggingMiddleware.CorrelationHeader).Single());
    }

    [Fact]
    public async Task Las_peticiones_rechazadas_tambien_reciben_id_de_correlacion()
    {
        // El logging va antes que la autenticación, así que un 401 también se registra.
        var response = await factory.CreateClient().GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains(RequestLoggingMiddleware.CorrelationHeader));
    }
}
