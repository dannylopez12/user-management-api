using System.Net;
using System.Net.Http.Json;
using UserManagementApi.Models;

namespace UserManagementApi.Tests;

/// <summary>Endpoints CRUD: GET, POST, PUT y DELETE.</summary>
public class CrudEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private HttpClient Client() => factory.CreateAuthenticatedClient();

    [Fact]
    public async Task POST_crea_un_usuario_y_devuelve_201_con_Location()
    {
        var response = await Client().PostUserAsync(HttpHelpers.ValidUser("crear@correo.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        Assert.True(user!.Id > 0);
        Assert.Equal("crear@correo.com", user.Email);
        Assert.True(user.Activo);
    }

    [Fact]
    public async Task GET_por_id_devuelve_el_usuario_creado()
    {
        var client = Client();
        var created = await (await client.PostUserAsync(HttpHelpers.ValidUser("leer@correo.com")))
            .Content.ReadFromJsonAsync<UserResponse>();

        var response = await client.GetAsync($"/api/users/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.Equal("leer@correo.com", user!.Email);
    }

    [Fact]
    public async Task GET_lista_devuelve_200_y_una_coleccion()
    {
        var client = Client();
        await client.PostUserAsync(HttpHelpers.ValidUser("lista@correo.com"));

        var users = await client.GetFromJsonAsync<List<UserResponse>>("/api/users");

        Assert.NotNull(users);
        Assert.Contains(users!, u => u.Email == "lista@correo.com");
    }

    [Fact]
    public async Task GET_lista_filtra_por_departamento()
    {
        var client = Client();
        await client.PostUserAsync(HttpHelpers.ValidUser("filtro@correo.com", departamento: "Ingeniería"));

        var users = await client.GetFromJsonAsync<List<UserResponse>>("/api/users?departamento=Ingeniería");

        Assert.NotNull(users);
        Assert.All(users!, u => Assert.Equal("Ingeniería", u.Departamento));
        Assert.Contains(users!, u => u.Email == "filtro@correo.com");
    }

    [Fact]
    public async Task GET_de_un_id_inexistente_devuelve_404()
    {
        var response = await Client().GetAsync("/api/users/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PUT_actualiza_el_usuario_y_conserva_la_fecha_de_creacion()
    {
        var client = Client();
        var created = await (await client.PostUserAsync(HttpHelpers.ValidUser("editar@correo.com")))
            .Content.ReadFromJsonAsync<UserResponse>();

        var response = await client.PutAsJsonAsync($"/api/users/{created!.Id}", new
        {
            nombre = "Ana Actualizada",
            email = "editar@correo.com",
            departamento = "Operaciones",
            fechaNacimiento = "1995-04-12",
            activo = false,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.Equal("Ana Actualizada", updated!.Nombre);
        Assert.Equal("Operaciones", updated.Departamento);
        Assert.False(updated.Activo);
        Assert.Equal(created.CreadoEn, updated.CreadoEn);
        Assert.NotNull(updated.ActualizadoEn);
    }

    [Fact]
    public async Task PUT_de_un_id_inexistente_devuelve_404()
    {
        var response = await Client().PutAsJsonAsync("/api/users/999999", HttpHelpers.ValidUser("fantasma@correo.com"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DELETE_elimina_el_usuario_y_devuelve_204()
    {
        var client = Client();
        var created = await (await client.PostUserAsync(HttpHelpers.ValidUser("borrar@correo.com")))
            .Content.ReadFromJsonAsync<UserResponse>();

        var deleted = await client.DeleteAsync($"/api/users/{created!.Id}");
        var lookup = await client.GetAsync($"/api/users/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
    }

    [Fact]
    public async Task DELETE_de_un_id_inexistente_devuelve_404()
    {
        var response = await Client().DeleteAsync("/api/users/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
