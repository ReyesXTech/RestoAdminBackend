using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        builder.ToTable("IdempotencyKeys");

        // Clave compuesta por tenant: dos restaurantes pueden usar la misma
        // X-Idempotency-Key sin pisarse la respuesta.
        builder.HasKey(x => new { x.TenantId, x.Key });

        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.ResponseBody).IsRequired();
        builder.Property(x => x.StatusCode).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.ExpiresAtUtc).IsRequired();

        builder.HasIndex(x => x.ExpiresAtUtc);
    }
}
