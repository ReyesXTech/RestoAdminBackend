using System.Security.Claims;

namespace RestoAdmin.Application.Abstractions.Services;

public interface IJwtService
{
    string GenerateToken(Guid userId, string fullName, string role);
    ClaimsPrincipal? ValidateToken(string token); // Devuelve ClaimsPrincipal o null
}