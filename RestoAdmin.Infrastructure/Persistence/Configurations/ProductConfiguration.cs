using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.DetailedDescription)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(p => p.ImageUrl)
            .HasMaxLength(500);

        // Mapear ValueObject Money como columns propias
        builder.OwnsOne(p => p.Price, price =>
        {
            price.Property(p => p.Amount)
                .HasColumnName("Price_Amount")
                .IsRequired()
                .HasColumnType("decimal(18,2)");

            price.Property(p => p.Currency)
                .HasColumnName("Price_Currency")
                .IsRequired()
                .HasMaxLength(3)
                .HasDefaultValue("CUP");
        });

        builder.Property(p => p.Category)
            .HasConversion<string>() // Guardar enum como string para legibilidad
            .HasMaxLength(50);

        builder.Property(p => p.IsActive)
            .HasDefaultValue(true);

        // Índices para búsquedas frecuentes
        builder.HasIndex(p => p.Name);
        builder.HasIndex(p => p.Category);
        builder.HasIndex(p => p.IsActive);
    }
}