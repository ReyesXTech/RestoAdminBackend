using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        // Clave compuesta
        builder.HasKey(oi => new { oi.OrderId, oi.ProductId });

        // Propiedades escalares
        builder.Property(oi => oi.TenantId).IsRequired();
        builder.Property(oi => oi.OrderId).IsRequired();
        builder.Property(oi => oi.ProductId).IsRequired();
        builder.Property(oi => oi.ProductName).IsRequired().HasMaxLength(200);
        builder.Property(oi => oi.Quantity).IsRequired();


        // Value Object Money
        builder.OwnsOne(oi => oi.UnitPrice, price =>
        {
            price.Property(p => p.Amount)
                .HasColumnName("UnitPrice_Amount")
                .IsRequired()
                .HasColumnType("decimal(18,2)");
            price.Property(p => p.Currency)
                .HasColumnName("UnitPrice_Currency")
                .IsRequired()
                .HasConversion<string>()           // 🔁 Convierte el enum a string en la BD
                .HasMaxLength(3)
                .HasDefaultValue(Currency.CUP);    // ✅ Valor por defecto usando el enum
        });

        // Índices adicionales
        builder.HasIndex(oi => oi.ProductId);
        builder.HasIndex(oi => oi.TenantId);
    }
}