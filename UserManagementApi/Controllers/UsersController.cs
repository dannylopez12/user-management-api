using Microsoft.AspNetCore.Mvc;
using UserManagementApi.Models;
using UserManagementApi.Services;

namespace UserManagementApi.Controllers;

/// <summary>Endpoints CRUD para la gestión de usuarios.</summary>
[ApiController]
[Route("api/users")]
[Produces("application/json")]
public class UsersController(IUserRepository repository, TimeProvider clock, ILogger<UsersController> logger)
    : ControllerBase
{
    /// <summary>GET /api/users — lista usuarios, con filtros opcionales.</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<UserResponse>>(StatusCodes.Status200OK)]
    public ActionResult<IEnumerable<UserResponse>> GetAll(
        [FromQuery] string? departamento, [FromQuery] bool? activo)
    {
        var users = repository.GetAll(departamento, activo);
        logger.LogInformation("Se devolvieron {Count} usuarios", users.Count);
        return Ok(users.Select(UserResponse.From));
    }

    /// <summary>GET /api/users/{id} — obtiene un usuario por su id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<UserResponse> GetById(int id)
    {
        var user = repository.GetById(id);
        if (user is null) return NotFoundUser(id);

        return Ok(UserResponse.From(user));
    }

    /// <summary>POST /api/users — crea un usuario.</summary>
    [HttpPost]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<UserResponse> Create([FromBody] CreateUserRequest request)
    {
        var email = Normalize(request.Email);

        if (repository.EmailExists(email))
            return Conflict(BuildProblem(
                "Correo duplicado", $"Ya existe un usuario con el correo {email}.", StatusCodes.Status409Conflict));

        var now = clock.GetUtcNow();
        var user = repository.Add(new User
        {
            Nombre = request.Nombre.Trim(),
            Email = email,
            Departamento = request.Departamento?.Trim(),
            FechaNacimiento = request.FechaNacimiento,
            CreadoEn = now,
        });

        logger.LogInformation("Usuario {UserId} creado", user.Id);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, UserResponse.From(user));
    }

    /// <summary>PUT /api/users/{id} — reemplaza los datos de un usuario existente.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<UserResponse> Update(int id, [FromBody] UpdateUserRequest request)
    {
        var existing = repository.GetById(id);
        if (existing is null) return NotFoundUser(id);

        var email = Normalize(request.Email);

        // Excluye al propio usuario: conservar su correo no debe contar como duplicado.
        if (repository.EmailExists(email, excluyendoId: id))
            return Conflict(BuildProblem(
                "Correo duplicado", $"Otro usuario ya usa el correo {email}.", StatusCodes.Status409Conflict));

        var updated = new User
        {
            Id = id,
            Nombre = request.Nombre.Trim(),
            Email = email,
            Departamento = request.Departamento?.Trim(),
            FechaNacimiento = request.FechaNacimiento,
            Activo = request.Activo,
            CreadoEn = existing.CreadoEn,
            ActualizadoEn = clock.GetUtcNow(),
        };

        repository.Update(updated);
        logger.LogInformation("Usuario {UserId} actualizado", id);
        return Ok(UserResponse.From(updated));
    }

    /// <summary>DELETE /api/users/{id} — elimina un usuario.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        if (!repository.Delete(id)) return NotFoundUser(id);

        logger.LogInformation("Usuario {UserId} eliminado", id);
        return NoContent();
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();

    private ObjectResult NotFoundUser(int id) => NotFound(BuildProblem(
        "Usuario no encontrado", $"No existe un usuario con id {id}.", StatusCodes.Status404NotFound));

    private ProblemDetails BuildProblem(string title, string detail, int status) => new()
    {
        Title = title,
        Detail = detail,
        Status = status,
        Instance = HttpContext.Request.Path,
    };
}
