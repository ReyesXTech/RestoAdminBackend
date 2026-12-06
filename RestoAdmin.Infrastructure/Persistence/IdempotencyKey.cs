using RestoAdmin.Domain.Common;

namespace RestoAdmin.Infrastructure.Persistence;

/// <summary>
/// Respuesta cacheada para una cabecera X-Idempotency-Key.
///
/// Cambio multi-tenant importante: la clave pasa a ser (TenantId, Key).
/// Antes la PK era solo <c>Key</c>, así que dos restaurantes que mandaran el
/// mismo identificador recibían la respuesta del otro: una fuga de datos real.
/// </summary>
public class IdempotencyKey : ITenantEntity
{
    public Guid TenantId { get; set; }
    public string Key { get; set; } = null!;
    public string ResponseBody { get; set; } = null!;
    public int StatusCode { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}
