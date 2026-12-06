using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Infrastructure.Persistence;
using System.Text.Json;

namespace RestoAdmin.API.Attributes;

[AttributeUsage(AttributeTargets.Method)]
public class IdempotentAttribute : Attribute, IAsyncActionFilter
{
    private const string HeaderName = "X-Idempotency-Key";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var keyValues))
        {
            await next();
            return;
        }

        var key = keyValues.ToString();
        if (string.IsNullOrWhiteSpace(key))
        {
            await next();
            return;
        }

        var cache = context.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();

        // La clave de caché lleva el tenant: antes era solo el valor del header,
        // así que dos restaurantes con la misma X-Idempotency-Key se devolvían
        // la respuesta del otro. La PK de la tabla también es (TenantId, Key).
        var tenantId = context.HttpContext.RequestServices
            .GetRequiredService<ITenantProvider>().TenantId;
        var cacheKey = $"Idempotency_{tenantId}_{key}";

        if (cache.TryGetValue(cacheKey, out CachedResponse? cached))
        {
            context.Result = new ContentResult
            {
                Content = cached!.ResponseBody,
                ContentType = "application/json",
                StatusCode = cached.StatusCode
            };
            return;
        }

        var dbContext = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var dbRecord = await dbContext.Set<IdempotencyKey>()
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Key == key);

        if (dbRecord != null)
        {
            cache.Set(cacheKey, new CachedResponse(dbRecord.ResponseBody, dbRecord.StatusCode), TimeSpan.FromHours(24));
            context.Result = new ContentResult
            {
                Content = dbRecord.ResponseBody,
                ContentType = "application/json",
                StatusCode = dbRecord.StatusCode
            };
            return;
        }

        var executed = await next();

        if (executed.Result is ObjectResult objectResult)
        {
            var responseBody = JsonSerializer.Serialize(objectResult.Value);
            var idempotencyKey = new IdempotencyKey
            {
                Key = key,
                ResponseBody = responseBody,
                StatusCode = objectResult.StatusCode ?? 200,
                CreatedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
            };

            await dbContext.Set<IdempotencyKey>().AddAsync(idempotencyKey);
            await dbContext.SaveChangesAsync();

            cache.Set(cacheKey, new CachedResponse(responseBody, idempotencyKey.StatusCode), TimeSpan.FromHours(24));
        }
    }

    private record CachedResponse(string ResponseBody, int StatusCode);
}