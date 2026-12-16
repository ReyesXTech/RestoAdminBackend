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

        // En Cuba el default es que el mensajero cobre el envío aparte.
        builder.Property(t => t.DeliveryFeeMode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.DeliveryFeeMode.Messenger);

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

        builder.Property(t => t.DeliveryEstimateMinutes);

        // Perfil público: todos nullable salvo el flag de reparto.
        builder.Property(t => t.Description).HasMaxLength(1000);
        builder.Property(t => t.Cuisine).HasMaxLength(100);
        builder.Property(t => t.PriceRange).HasMaxLength(20);

        builder.Property(t => t.AddressCity).HasMaxLength(100);
        builder.Property(t => t.AddressMunicipality).HasMaxLength(100);
        builder.Property(t => t.AddressStreet).HasMaxLength(200);
        builder.Property(t => t.AddressReference).HasMaxLength(500);
        builder.Property(t => t.AddressCountry).HasMaxLength(100);
        builder.Property(t => t.PostalCode).HasMaxLength(20);

        builder.Property(t => t.Latitude);
        builder.Property(t => t.Longitude);

        builder.Property(t => t.PublicPhone).HasMaxLength(30);
        builder.Property(t => t.WhatsApp).HasMaxLength(30);
        builder.Property(t => t.PublicEmail).HasMaxLength(200);
        builder.Property(t => t.Website).HasMaxLength(300);
        builder.Property(t => t.Instagram).HasMaxLength(200);
        builder.Property(t => t.Facebook).HasMaxLength(200);

        builder.Property(t => t.OpeningHoursJson).HasColumnType("text");
        builder.Property(t => t.LogoUrl).HasMaxLength(500);
        builder.Property(t => t.CoverUrl).HasMaxLength(500);

        builder.Property(t => t.DeliveryFee).HasPrecision(18, 2);
        builder.Property(t => t.MinimumOrder).HasPrecision(18, 2);
        builder.Property(t => t.DeliveryZones).HasColumnType("text");

        // Reparto (Beta): siempre tiene valor; apagado por defecto.
        builder.Property(t => t.CourierEnabled)
            .IsRequired()
            .HasDefaultValue(false);

        // Texto libre: los límites cambian sin migrar el esquema.
        builder.Property(t => t.LimitsJson).HasColumnType("text");

        builder.Property(t => t.TrialEndsAtUtc);
        builder.Property(t => t.CurrentPeriodEndUtc);

        builder.HasIndex(t => t.Status);
    }
}
