using System.Reflection;
using Microsoft.EntityFrameworkCore;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence.Configurations;

namespace RestoAdmin.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    private readonly ITenantProvider _tenantProvider;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ITenantProvider tenantProvider) : base(options)
    {
        _tenantProvider = tenantProvider;
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<User> Users => Set<User>();
    public DbSet<CurrentExchangeRate> CurrentExchangeRates => Set<CurrentExchangeRate>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<TokenBlacklist> TokenBlacklist => Set<TokenBlacklist>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantApiKey> TenantApiKeys => Set<TenantApiKey>();
    public DbSet<WhatsAppInstance> WhatsAppInstances => Set<WhatsAppInstance>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<TenantInvitation> TenantInvitations => Set<TenantInvitation>();
    public DbSet<AuthAuditLog> AuthAuditLogs => Set<AuthAuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<TenantRequest> TenantRequests => Set<TenantRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas las configuraciones de entidad (IEntityTypeConfiguration<T>) del assembly actual
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new IdempotencyKeyConfiguration());
        modelBuilder.ApplyConfiguration(new TokenBlacklistConfiguration());

        // Configuración global para CreatedAtUtc (solo se asigna una vez al insertar)
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(BaseEntity.CreatedAtUtc))
                    .ValueGeneratedOnAdd(); // EF asigna DateTime.UtcNow al hacer INSERT
            }
        }

        // Filtro global por tenant. Se aplica automáticamente a TODA entidad que
        // implemente ITenantEntity: no hay lista que mantener a mano y no se puede
        // olvidar una entidad nueva.
        ApplyTenantQueryFilters(modelBuilder);
    }

    /// <summary>
    /// Recorre el modelo y añade <c>HasQueryFilter(e => e.TenantId == tenant)</c> a
    /// cada entidad de negocio.
    ///
    /// Se hace con reflexión porque el filtro necesita ser genérico por tipo
    /// (<c>modelBuilder.Entity&lt;T&gt;()</c>), y así una entidad nueva queda protegida
    /// sin tocar este archivo.
    /// </summary>
    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
        var setFilter = typeof(ApplicationDbContext)
            .GetMethod(nameof(SetTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Las entidades derivadas heredan el filtro de la base; aplicarlo dos
            // veces provoca un error de EF.
            if (entityType.BaseType is not null) continue;

            if (!typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType)) continue;

            setFilter
                .MakeGenericMethod(entityType.ClrType)
                .Invoke(this, new object[] { modelBuilder });
        }
    }

    /// <summary>
    /// El filtro "falla cerrado": si no hay tenant resuelto, <c>TenantId == null</c>
    /// no coincide con ninguna fila y la consulta devuelve vacío. Es preferible a
    /// devolver datos de más.
    /// </summary>
    private void SetTenantFilter<TEntity>(ModelBuilder modelBuilder)
        where TEntity : class, ITenantEntity
    {
        modelBuilder.Entity<TEntity>()
            .HasQueryFilter(e => e.TenantId == _tenantProvider.TenantId);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Actualizar UpdatedAtUtc en todas las entidades modificadas que hereden de BaseEntity
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(BaseEntity.UpdatedAtUtc)).CurrentValue = DateTime.UtcNow;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
