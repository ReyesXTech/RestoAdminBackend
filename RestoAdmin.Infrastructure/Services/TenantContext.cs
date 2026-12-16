using RestoAdmin.Application.Abstractions.Services;

namespace RestoAdmin.Infrastructure.Services;

/// <summary>
/// Implementación scoped de ITenantProvider.
///
/// Vive una sola vez por petición. El middleware de resolución la rellena al
/// principio y a partir de ahí todo el mundo (DbContext, interceptor, handlers)
/// lee el mismo valor. Que sea mutable es un mal necesario, pero está blindado:
/// solo se puede escribir por <see cref="Begin"/>, y solo el middleware y el
/// seed la llaman.
/// </summary>
public sealed class TenantContext : ITenantProvider, ITenantScope
{
    private Guid? _tenantId;
    private string? _slug;

    public Guid? TenantId => _tenantId;

    public string? Slug => _slug;

    public bool IsResolved => _tenantId.HasValue && _tenantId.Value != Guid.Empty;

    public void Begin(Guid tenantId, string? slug = null)
    {
        if (tenantId == Guid.Empty)
            throw new InvalidOperationException(
                "No se puede fijar el tenant a Guid.Empty: significa 'sin tenant' y rompería el aislamiento.");

        _tenantId = tenantId;
        _slug = slug;
    }

    // El objeto es scoped: al terminar el request, el contenedor lo descarta.
    // No hace falta limpiar nada, pero implementamos IDisposable para que el
    // uso sea explícito (using var scope = ...) en el seed.
    public void Dispose()
    {
        _tenantId = null;
        _slug = null;
    }
}
