using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Common;

namespace RestoAdmin.Infrastructure.Persistence.Interceptors;

/// <summary>
/// "Sellado" del tenant en el momento de guardar.
///
/// Qué hace, y por qué es la segunda línea de defensa (la primera es el filtro
/// global de lectura):
///
///  - En un INSERT, pone el TenantId del contexto IGNORANDO lo que venga en la
///    entidad. Si un atacante logra meter un tenantId ajeno en el body, se
///    guarda con el suyo. Esto cubre el caso 3 de las pruebas del doc 01 §9.
///
///  - En un UPDATE, verifica que la fila sigue siendo del tenant actual y marca
///    la columna TenantId como no modificable. Así nadie puede "mover" una fila
///    a otro restaurante.
///
///  - Si no hay tenant resuelto y se intenta INSERTAR, LANZA. Preferimos un error
///    ruidoso a una fila huérfana que después ningún filtro devuelve.
/// </summary>
public sealed class TenantStampInterceptor : SaveChangesInterceptor
{
    private readonly ITenantProvider _tenantProvider;

    public TenantStampInterceptor(ITenantProvider tenantProvider)
    {
        _tenantProvider = tenantProvider;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null) return;

        var resolved = _tenantProvider.IsResolved;
        var currentTenantId = _tenantProvider.TenantId ?? Guid.Empty;

        foreach (var entry in context.ChangeTracker.Entries<ITenantEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (!resolved)
                        throw new InvalidOperationException(
                            $"No se puede guardar '{entry.Metadata.ClrType.Name}' sin tenant resuelto. " +
                            "Envolvé la operación en un TenantScope (seed/jobs) o revisá la autenticación del request.");

                    entry.Entity.TenantId = currentTenantId;
                    break;

                case EntityState.Modified:
                    if (resolved && entry.Entity.TenantId != currentTenantId)
                        throw new InvalidOperationException(
                            $"Intento de modificar '{entry.Metadata.ClrType.Name}' de otro tenant. " +
                            "Esto no debería ocurrir nunca: el filtro global ya lo impide.");

                    // La pertenencia no se cambia por UPDATE, ni siquiera en tu propio tenant.
                    entry.Property(nameof(ITenantEntity.TenantId)).IsModified = false;
                    break;
            }
        }
    }
}
