namespace RestoAdmin.Application.Abstractions.Services;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? FullName { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}