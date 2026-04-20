using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using RestoAdmin.Application.Abstractions.Interfaces;

namespace RestoAdmin.API.Middleware;

public class TokenBlacklistMiddleware
{
    private readonly RequestDelegate _next;

    public TokenBlacklistMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var authHeader = context.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring("Bearer ".Length).Trim();

            // Usar un scope para acceder al repositorio
            var repo = context.RequestServices.GetRequiredService<ITokenBlacklistRepository>();
            if (await repo.IsTokenRevokedAsync(token))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("Token revocado. Por favor, inicie sesión nuevamente.");
                return;
            }
        }

        await _next(context);
    }
}