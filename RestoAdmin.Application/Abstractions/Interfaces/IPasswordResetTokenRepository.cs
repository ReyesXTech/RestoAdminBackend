using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Abstractions.Interfaces;

public interface IPasswordResetTokenRepository
{
    Task CreateAsync(PasswordResetToken token, CancellationToken ct = default);

    /// <summary>Devuelve el token con seguimiento (para poder marcarlo usado).</summary>
    Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>Invalida los tokens activos del usuario (al emitir uno nuevo o usarlo).</summary>
    Task InvalidateActiveForUserAsync(Guid userId, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}
