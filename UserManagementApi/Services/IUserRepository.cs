using UserManagementApi.Models;

namespace UserManagementApi.Services;

public interface IUserRepository
{
    IReadOnlyList<User> GetAll(string? departamento = null, bool? activo = null);
    User? GetById(int id);
    bool EmailExists(string email, int? excluyendoId = null);
    User Add(User user);
    bool Update(User user);
    bool Delete(int id);
}
