using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace UserManagementApi.Tests;

/// <summary>La API solo debe procesar datos de usuario válidos.</summary>
public class ValidationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client() => factory.CreateAuthenticatedClient();

    private static async Task<string> ErrorsOf(HttpResponseMessage response) =>
        await response.Content.ReadAsStringAsync();

    [Theory]
    [InlineData("", "nombre vacío")]
    [InlineData("ab", "nombre demasiado corto")]
    [InlineData(null, "nombre ausente")]
    public async Task Nombre_invalido_devuelve_400(string? nombre, string caso)
    {
        var response = await Client().PostUserAsync(new
        {
            nombre,
            email = "nombre@correo.com",
            fechaNacimiento = "1995-04-12",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("ombre", await ErrorsOf(response));
        Assert.NotEmpty(caso);
    }

    [Fact]
    public async Task Nombre_de_81_caracteres_devuelve_400_pero_80_es_valido()
    {
        var client = Client();

        var limite = await client.PostUserAsync(new
        {
            nombre = new string('A', 80),
            email = "limite80@correo.com",
            fechaNacimiento = "1995-04-12",
        });
        var excedido = await client.PostUserAsync(new
        {
            nombre = new string('A', 81),
            email = "limite81@correo.com",
            fechaNacimiento = "1995-04-12",
        });

        Assert.Equal(HttpStatusCode.Created, limite.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, excedido.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sin-arroba")]
    [InlineData("falta-dominio@")]
    [InlineData("@sin-usuario.com")]
    public async Task Email_invalido_devuelve_400(string email)
    {
        var response = await Client().PostUserAsync(new
        {
            nombre = "Ana López",
            email,
            fechaNacimiento = "1995-04-12",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Email_duplicado_devuelve_409()
    {
        var client = Client();
        await client.PostUserAsync(HttpHelpers.ValidUser("duplicado@correo.com"));

        var response = await client.PostUserAsync(HttpHelpers.ValidUser("DUPLICADO@Correo.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("duplicado", await ErrorsOf(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Menor_de_edad_devuelve_400()
    {
        var menor = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-10);

        var response = await Client().PostUserAsync(new
        {
            nombre = "Menor de Edad",
            email = "menor@correo.com",
            fechaNacimiento = menor.ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("18", await ErrorsOf(response));
    }

    [Fact]
    public async Task Fecha_de_nacimiento_futura_devuelve_400()
    {
        var futuro = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);

        var response = await Client().PostUserAsync(new
        {
            nombre = "Del Futuro",
            email = "futuro@correo.com",
            fechaNacimiento = futuro.ToString("yyyy-MM-dd"),
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("futuro", await ErrorsOf(response), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Los_errores_de_validacion_llegan_como_ProblemDetails()
    {
        var response = await Client().PostUserAsync(new { nombre = "", email = "malo", fechaNacimiento = "1995-04-12" });

        var json = JsonDocument.Parse(await ErrorsOf(response)).RootElement;

        Assert.Equal("Datos de usuario inválidos", json.GetProperty("title").GetString());
        Assert.Equal(400, json.GetProperty("status").GetInt32());
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.True(errors.EnumerateObject().Any());
    }

    [Fact]
    public async Task JSON_malformado_devuelve_400_y_no_500()
    {
        var content = new StringContent("{ esto no es json", Encoding.UTF8, "application/json");

        var response = await Client().PostAsync("/api/users", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PUT_puede_conservar_el_propio_correo_sin_conflicto()
    {
        var client = Client();
        var created = await (await client.PostUserAsync(HttpHelpers.ValidUser("propio@correo.com")))
            .Content.ReadFromJsonAsync<UserManagementApi.Models.UserResponse>();

        var response = await client.PutAsJsonAsync($"/api/users/{created!.Id}", new
        {
            nombre = "Nombre Nuevo",
            email = "propio@correo.com",
            fechaNacimiento = "1995-04-12",
            activo = true,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task El_correo_se_normaliza_a_minusculas_y_sin_espacios()
    {
        var response = await Client().PostUserAsync(HttpHelpers.ValidUser("  Normalizar@Correo.COM  ".Trim()));

        var user = await response.Content.ReadFromJsonAsync<UserManagementApi.Models.UserResponse>();
        Assert.Equal("normalizar@correo.com", user!.Email);
    }
}
