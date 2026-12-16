using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface ITenantInvitationRepository
{
    Task CreateAsync(TenantInvitation invitation, CancellationToken ct = default);

    /// <summary>Con seguimiento, para poder marcarla aceptada.</summary>
    Task<TenantInvitation?> GetByHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>Invalida las invitaciones pendientes de ese email en el tenant.</summary>
    Task InvalidatePendingAsync(Guid tenantId, string email, CancellationToken ct = default);

    Task<bool> HasPendingAsync(Guid tenantId, string email, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}
