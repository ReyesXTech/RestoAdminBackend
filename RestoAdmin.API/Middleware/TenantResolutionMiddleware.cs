using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.API.Middleware;

/// <summary>
/// Decide, una sola vez por petición, a qué restaurante pertenece el request.
///
/// Orden de resolución:
///   1. Claim <c>tenant_id</c> del JWT  → es el caso normal del dashboard.
///   2. Cabecera <c>X-Tenant-Slug</c>   → endpoints públicos y login multi-tenant.
///   3. API key del bot                 → fase 1b (tabla TenantApiKeys).
///
/// Debe ir DESPUÉS de UseAuthentication (necesita el usuario ya poblado) y ANTES
/// de UseAuthorization y del primer uso del DbContext.
///
/// Si no resuelve nada, NO falla la petición: el filtro global devolverá vacío.
/// Así el login (que no tiene tenant todavía) puede funcionar.
/// </summary>
public class TenantResolutionMiddleware
{
    public const string TenantSlugHeader = "X-Tenant-Slug";
    public const string TenantIdClaim = "tenant_id";

    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ITenantProvider tenantProvider,
        ITenantScope tenantScope,
        ITenantRepository tenantRepository,
        ILogger<TenantResolutionMiddleware> logger)
    {
        if (tenantProvider.IsResolved)
        {
            await _next(context);
            return;
        }

        // 1. JWT (dashboard)
        var claimValue = context.User?.FindFirst(TenantIdClaim)?.Value;
        if (Guid.TryParse(claimValue, out var tenantFromJwt) && tenantFromJwt != Guid.Empty)
        {
            tenantScope.Begin(tenantFromJwt);
            await _next(context);
            return;
        }

        // 2. Cabecera X-Tenant-Slug (login, endpoints públicos, desarrollo)
        var rawSlug = context.Request.Headers[TenantSlugHeader].ToString();
        if (!string.IsNullOrWhiteSpace(rawSlug))
        {
            var slug = rawSlug.Trim().ToLowerInvariant();
            var tenantId = await tenantRepository.GetIdBySlugAsync(slug, context.RequestAborted);

            if (tenantId.HasValue)
            {
                tenantScope.Begin(tenantId.Value, slug);
            }
            else
            {
                // No se resuelve, pero no se bloquea: el login devolverá un error
                // claro y los endpoints con filtro devolverán vacío.
                logger.LogWarning("Se recibió X-Tenant-Slug '{Slug}' pero no corresponde a ningún restaurante.", slug);
            }
        }

        await _next(context);
    }
}
