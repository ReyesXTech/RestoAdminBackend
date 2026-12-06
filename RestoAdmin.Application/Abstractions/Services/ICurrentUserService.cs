namespace RestoAdmin.Application.Abstractions.Services;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? FullName { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }

    /// <summary>
    /// Restaurante del usuario autenticado. Sale del mismo <c>ITenantProvider</c>
    /// que usa el DbContext, para que no puedan discrepar.
    /// </summary>
    Guid? TenantId { get; }
}
