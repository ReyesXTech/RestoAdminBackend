namespace RestoAdmin.Application.Abstractions.Services;

/// <summary>
/// Quién es el restaurante de la petición actual.
///
/// Es la pieza de la que cuelga todo el aislamiento: el <c>ApplicationDbContext</c>
/// lo consulta para aplicar el filtro global, y el interceptor de sellado para
/// escribir el TenantId en cada fila nueva.
///
/// Se resuelve una sola vez por request (en <c>TenantResolutionMiddleware</c>) y
/// se guarda en un objeto scoped. No consulta la base de datos en cada acceso.
/// </summary>
public interface ITenantProvider
{
    /// <summary>Restaurante resuelto, o <c>null</c> si la petición no tiene tenant.</summary>
    Guid? TenantId { get; }

    /// <summary>Slug del restaurante (si se resolvió por subdominio o cabecera).</summary>
    string? Slug { get; }

    /// <summary>
    /// <c>true</c> cuando hay un tenant real asignado.
    /// Si es <c>false</c>, el filtro global no devuelve ninguna fila (falla cerrado).
    /// </summary>
    bool IsResolved { get; }
}

/// <summary>
/// Permite asignar el tenant al contexto actual.
///
/// Lo usan SOLO dos sitios: el middleware de resolución (con el tenant del JWT o
/// del slug) y el arranque/seed (con un <c>TenantScope</c> explícito). Ningún
/// handler de negocio debe llamarlo: si un handler pudiera cambiar el tenant,
/// tendríamos exactamente el agujero que estamos intentando cerrar.
/// </summary>
public interface ITenantScope : IDisposable
{
    /// <summary>Fija el tenant para el resto del scope actual.</summary>
    void Begin(Guid tenantId, string? slug = null);
}
