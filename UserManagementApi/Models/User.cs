namespace UserManagementApi.Models;

/// <summary>Usuario almacenado por la API.</summary>
public class User
{
    public int Id { get; set; }
    public required string Nombre { get; set; }
    public required string Email { get; set; }
    public string? Departamento { get; set; }
    public DateOnly FechaNacimiento { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset CreadoEn { get; set; }
    public DateTimeOffset? ActualizadoEn { get; set; }
}
