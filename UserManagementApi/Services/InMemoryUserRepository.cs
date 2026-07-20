using UserManagementApi.Models;

namespace UserManagementApi.Services;

/// <summary>
/// Almacén en memoria protegido con un candado. Se registra como singleton, así que
/// varias peticiones simultáneas comparten la misma instancia y necesitan sincronización.
/// </summary>
public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly Dictionary<int, User> _users = [];
    private readonly Lock _gate = new();
    private int _nextId = 1;

    public IReadOnlyList<User> GetAll(string? departamento = null, bool? activo = null)
    {
        lock (_gate)
        {
            IEnumerable<User> query = _users.Values;

            if (!string.IsNullOrWhiteSpace(departamento))
                query = query.Where(u => string.Equals(u.Departamento, departamento, StringComparison.OrdinalIgnoreCase));

            if (activo is not null)
                query = query.Where(u => u.Activo == activo);

            return [.. query.OrderBy(u => u.Id)];
        }
    }

    public User? GetById(int id)
    {
        lock (_gate) return _users.GetValueOrDefault(id);
    }

    public bool EmailExists(string email, int? excluyendoId = null)
    {
        lock (_gate)
            return _users.Values.Any(u =>
                u.Id != excluyendoId &&
                string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
    }

    public User Add(User user)
    {
        lock (_gate)
        {
            user.Id = _nextId++;
            _users[user.Id] = user;
            return user;
        }
    }

    public bool Update(User user)
    {
        lock (_gate)
        {
            if (!_users.ContainsKey(user.Id)) return false;
            _users[user.Id] = user;
            return true;
        }
    }

    public bool Delete(int id)
    {
        lock (_gate) return _users.Remove(id);
    }
}
