using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IAuthAuditLogRepository
{
    Task AddAsync(AuthAuditLog log, CancellationToken ct = default);

    /// <summary>Últimos eventos del restaurante indicado (o de todos si es null).</summary>
    Task<IReadOnlyList<AuthAuditLog>> GetLatestAsync(Guid? tenantId, int take, CancellationToken ct = default);
}
