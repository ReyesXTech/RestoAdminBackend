using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class WhatsAppInstanceConfiguration : IEntityTypeConfiguration<WhatsAppInstance>
{
    public void Configure(EntityTypeBuilder<WhatsAppInstance> builder)
    {
        builder.ToTable("WhatsAppInstances");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();

        builder.Property(i => i.InstanceName)
            .IsRequired()
            .HasMaxLength(WhatsAppInstance.MaxInstanceNameLength);

        // Único en todo el sistema: es la clave con la que n8n resuelve el tenant.
        // Si dos restaurantes compartieran nombre de instancia, la resolución sería
        // ambigua y el bot de uno leería el menú del otro.
        builder.HasIndex(i => i.InstanceName).IsUnique();

        builder.Property(i => i.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Domain.Enums.WhatsAppInstanceStatus.Creating);

        builder.Property(i => i.PhoneNumber)
            .HasMaxLength(WhatsAppInstance.MaxPhoneLength);

        builder.HasIndex(i => i.TenantId);
    }
}
