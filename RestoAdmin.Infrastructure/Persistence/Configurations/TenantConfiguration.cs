using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenants");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(Tenant.MaxNameLength);

        builder.Property(t => t.Slug)
            .IsRequired()
            .HasMaxLength(Tenant.MaxSlugLength);

        // El slug identifica al restaurante en la URL y en la cabecera X-Tenant-Slug:
        // debe ser único en todo el sistema (no por tenant, es el tenant).
        builder.HasIndex(t => t.Slug).IsUnique();

        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.TenantStatus.Trial);

        builder.Property(t => t.PlanCode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.TenantPlan.Basico);

        builder.Property(t => t.WhatsAppMode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.WhatsAppMode.Qr);

        builder.Property(t => t.TimeZone)
            .IsRequired()
            .HasMaxLength(100)
            .HasDefaultValue("America/Havana");

        builder.Property(t => t.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("CUP");

        builder.Property(t => t.PaymentInstructions)
            .HasMaxLength(1000);

        // Texto libre: los límites cambian sin migrar el esquema.
        builder.Property(t => t.LimitsJson).HasColumnType("text");

        builder.Property(t => t.TrialEndsAtUtc);
        builder.Property(t => t.CurrentPeriodEndUtc);

        builder.HasIndex(t => t.Status);
    }
}
