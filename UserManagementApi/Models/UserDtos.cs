using System.ComponentModel.DataAnnotations;

namespace UserManagementApi.Models;

/// <summary>Datos aceptados al crear un usuario (POST).</summary>
public class CreateUserRequest : IValidatableObject
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 80 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
    [StringLength(120, ErrorMessage = "El correo no puede exceder 120 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "El departamento no puede exceder 50 caracteres.")]
    public string? Departamento { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    public DateOnly FechaNacimiento { get; set; }

    /// <summary>Regla que las anotaciones no cubren: el usuario debe ser mayor de edad.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var edad = hoy.Year - FechaNacimiento.Year;
        if (FechaNacimiento > hoy.AddYears(-edad)) edad--;

        if (FechaNacimiento > hoy)
            yield return new ValidationResult(
                "La fecha de nacimiento no puede estar en el futuro.", [nameof(FechaNacimiento)]);
        else if (edad < 18)
            yield return new ValidationResult(
                "El usuario debe ser mayor de 18 años.", [nameof(FechaNacimiento)]);
    }
}

/// <summary>Datos aceptados al actualizar un usuario (PUT).</summary>
public class UpdateUserRequest : CreateUserRequest
{
    public bool Activo { get; set; } = true;
}

/// <summary>Representación devuelta al cliente.</summary>
public record UserResponse(
    int Id,
    string Nombre,
    string Email,
    string? Departamento,
    DateOnly FechaNacimiento,
    bool Activo,
    DateTimeOffset CreadoEn,
    DateTimeOffset? ActualizadoEn)
{
    public static UserResponse From(User u) =>
        new(u.Id, u.Nombre, u.Email, u.Departamento, u.FechaNacimiento, u.Activo, u.CreadoEn, u.ActualizadoEn);
}
