using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(200);

        // FullName era único GLOBAL y se usaba como login. En un SaaS cada
        // restaurante tendrá su propio "admin", así que la unicidad pasa a ser
        // POR TENANT. (El login entre tenants se resuelve aparte; ver bitácora H8.)
        builder.HasIndex(u => new { u.TenantId, u.FullName })
            .IsUnique();

        builder.OwnsOne(u => u.Phone, phone =>
        {
            phone.Property(p => p.Value)
                .HasColumnName("Phone_Value")
                .HasMaxLength(20);
        });

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(500);

        // Email de login: único en TODO el sistema, no por tenant.
        // Es lo que permite entrar sin saber a qué restaurante perteneces.
        // Nullable para no romper usuarios históricos; las altas nuevas lo exigen.
        builder.Property(u => u.Email)
            .HasMaxLength(Domain.Entities.User.MaxEmailLength);

        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.LastLoginUtc);
        builder.Property(u => u.IsActive)
            .HasDefaultValue(true);

        // Índice compuesto para búsqueda rápida en login (siempre dentro de un tenant)
        builder.HasIndex(u => new { u.TenantId, u.FullName, u.IsActive });
    }
}