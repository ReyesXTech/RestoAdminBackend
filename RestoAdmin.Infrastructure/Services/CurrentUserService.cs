using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITenantProvider _tenantProvider;

    public CurrentUserService(
        IHttpContextAccessor httpContextAccessor,
        ITenantProvider tenantProvider)
    {
        _httpContextAccessor = httpContextAccessor;
        _tenantProvider = tenantProvider;
    }

    public Guid? UserId
    {
        get
        {
            var id = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(id, out var parsed) ? parsed : null;
        }
    }

    public string? FullName => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value;
    public string? Role => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    /// <summary>
    /// Sale del mismo ITenantProvider que usa el DbContext. Si lo sacáramos del
    /// claim por separado, podrían desincronizarse y tendríamos un handler
    /// creyendo que trabaja para un restaurante mientras el filtro usa otro.
    /// </summary>
    public Guid? TenantId => _tenantProvider.IsResolved ? _tenantProvider.TenantId : null;
}
