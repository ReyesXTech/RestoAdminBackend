using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace RestoAdmin.API.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class JwtOrApiKeyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var configuredApiKey = configuration["ApiKey"];

        // 1. Si ya está autenticado por JWT (el middleware de JWT establece Identity.IsAuthenticated)
        if (context.HttpContext.User.Identity?.IsAuthenticated == true)
        {
            return; // Acceso concedido por JWT
        }

        // 2. Intentar autenticación por API Key
        if (context.HttpContext.Request.Headers.TryGetValue("X-Api-Key", out var extractedApiKey))
        {
            if (!string.IsNullOrEmpty(configuredApiKey) && configuredApiKey.Equals(extractedApiKey))
            {
                // Crear un ClaimsPrincipal básico para que la solicitud no sea "anónima"
                var claims = new[]
                {
                    new Claim(ClaimTypes.Role, "ApiAgent"),
                    new Claim("auth_type", "api_key")
                };
                var identity = new ClaimsIdentity(claims, "ApiKey");
                context.HttpContext.User = new ClaimsPrincipal(identity);
                return; // Acceso concedido por API Key
            }
        }

        // 3. Si no es JWT ni API Key válida → 401
        context.Result = new UnauthorizedResult();
    }
}