using Microsoft.EntityFrameworkCore;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Infrastructure.Persistence.Configurations;

namespace RestoAdmin.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<User> Users => Set<User>();
    public DbSet<CurrentExchangeRate> CurrentExchangeRates => Set<CurrentExchangeRate>();
    public DbSet<DraftOrder> DraftOrders => Set<DraftOrder>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<TokenBlacklist> TokenBlacklist => Set<TokenBlacklist>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas las configuraciones de entidad (IEntityTypeConfiguration<T>) del assembly actual
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new IdempotencyKeyConfiguration());
        modelBuilder.ApplyConfiguration(new DraftOrderConfiguration());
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