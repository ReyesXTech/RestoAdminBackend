using Microsoft.AspNetCore.Http;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Services;

public class HttpRequestContext : IRequestContext
{
    private readonly IHttpContextAccessor _accessor;

    public HttpRequestContext(IHttpContextAccessor accessor) => _accessor = accessor;

    public string? IpAddress
    {
        get
        {
            var http = _accessor.HttpContext;
            if (http is null) return null;

            // Si algún día hay proxy delante, X-Forwarded-For es lo primero.
            var forwarded = http.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwarded))
                return forwarded.Split(',')[0].Trim();

            return http.Connection.RemoteIpAddress?.ToString();
        }
    }

    public string? UserAgent
    {
        get
        {
            var ua = _accessor.HttpContext?.Request.Headers.UserAgent.ToString();
            return string.IsNullOrWhiteSpace(ua) ? null : ua[..Math.Min(ua.Length, 300)];
        }
    }
}
