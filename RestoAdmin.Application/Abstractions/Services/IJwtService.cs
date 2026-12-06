using System.Security.Claims;

namespace RestoAdmin.Application.Abstractions.Services;

public interface IJwtService
{
    /// <summary>
    /// Emite un JWT con el tenant dentro. Sin ese claim, el backend no podría
    /// saber de qué restaurante es el usuario y el filtro global no devolvería nada.
    /// </summary>
    string GenerateToken(Guid userId, string fullName, string role, Guid tenantId);

    ClaimsPrincipal? ValidateToken(string token); // Devuelve ClaimsPrincipal o null
}
