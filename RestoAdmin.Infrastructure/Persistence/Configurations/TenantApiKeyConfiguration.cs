using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class TenantApiKeyConfiguration : IEntityTypeConfiguration<TenantApiKey>
{
    public void Configure(EntityTypeBuilder<TenantApiKey> builder)
    {
        builder.ToTable("TenantApiKeys");

        builder.HasKey(k => k.Id);

        builder.Property(k => k.TenantId).IsRequired();

        builder.Property(k => k.Name)
            .IsRequired()
            .HasMaxLength(TenantApiKey.MaxNameLength);

        builder.Property(k => k.KeyHash)
            .IsRequired()
            .HasMaxLength(TenantApiKey.HashLength);

        // El hash debe ser único en TODO el sistema, no por tenant: si dos
        // restaurantes tuvieran la misma clave, no se podría saber cuál llamó.
        builder.HasIndex(k => k.KeyHash).IsUnique();

        builder.Property(k => k.KeyPrefix)
            .IsRequired()
            .HasMaxLength(TenantApiKey.PrefixLength + 2);

        builder.Property(k => k.IsActive).HasDefaultValue(true);

        builder.HasIndex(k => k.TenantId);
    }
}
