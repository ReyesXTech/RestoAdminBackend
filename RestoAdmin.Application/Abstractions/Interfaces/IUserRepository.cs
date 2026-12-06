using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<User>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Busca dentro del tenant del request (filtro global).</summary>
    Task<User?> GetByCredentialsAsync(string fullName, CancellationToken ct = default);

    /// <summary>
    /// Busca en un tenant concreto ignorando el filtro global.
    ///
    /// Solo lo usa el login: en ese momento todavía no hay tenant resuelto
    /// (el usuario es quien lo va a determinar), así que no se puede depender
    /// del filtro. Es la única excepción documentada del sistema.
    /// </summary>
    Task<User?> GetByCredentialsAsync(string fullName, Guid tenantId, CancellationToken ct = default);

    Task<Guid> CreateAsync(User user, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
