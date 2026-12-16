using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Enums;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.CustomerId)
            .IsRequired();

        builder.Property(o => o.ClientName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(o => o.InternalNote)
            .HasMaxLength(500);

        // Mapear ValueObject Address como owned type
        builder.OwnsOne(o => o.DeliveryAddress, address =>
        {
            address.Property(a => a.City).HasColumnName("Delivery_City").IsRequired().HasMaxLength(100);
            address.Property(a => a.Municipality).HasColumnName("Delivery_Municipality").IsRequired().HasMaxLength(100);
            address.Property(a => a.Street).HasColumnName("Delivery_Street").IsRequired().HasMaxLength(400);
            address.Property(a => a.AdditionalInfo).HasColumnName("Delivery_AdditionalInfo").HasMaxLength(500);
        });

        // Mapear ValueObject PhoneNumber como owned type
        builder.OwnsOne(o => o.Phone, phone =>
        {
            phone.Property(p => p.Value)
                .HasColumnName("Phone_Value")
                .IsRequired()
                .HasMaxLength(20);
        });

        // Mapear ValueObject Money para Total
        builder.OwnsOne(o => o.Total, total =>
        {
            total.Property(t => t.Amount)
                .HasColumnName("Total_Amount")
                .IsRequired()
                .HasColumnType("decimal(18,2)");
            total.Property(t => t.Currency)
                .HasColumnName("Total_Currency")
                .IsRequired()
                .HasConversion<string>()        // ← Convierte enum a string
                .HasMaxLength(3)
                .HasDefaultValue(Currency.CUP);  // Opcional: usar el enum en lugar de string
        });

        builder.Property(o => o.DeliveryZoneName).HasMaxLength(120);
        builder.Property(o => o.DeliveryFeeOwner)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.OwnsOne(o => o.DeliveryFee, fee =>
        {
            fee.Property(f => f.Amount)
                .HasColumnName("DeliveryFee_Amount")
                .HasColumnType("decimal(18,2)");
            fee.Property(f => f.Currency)
                .HasColumnName("DeliveryFee_Currency")
                .HasConversion<string>()
                .HasMaxLength(3);
        });

        builder.OwnsOne(o => o.RestaurantPayment, payment =>
        {
            payment.Property(p => p.Amount)
                .HasColumnName("RestaurantPayment_Amount")
                .HasColumnType("decimal(18,2)");
            payment.Property(p => p.Currency)
                .HasColumnName("RestaurantPayment_Currency")
                .HasConversion<string>()
                .HasMaxLength(3);
        });

        builder.Property(o => o.CreationAtUtc)
            .IsRequired();

        builder.Property(o => o.DesiredDeliveryAtUtc)
            .IsRequired();

        builder.Property(o => o.ReadyAtUtc);
        builder.Property(o => o.ReadyNotificationSentAtUtc);
        builder.Property(o => o.CanceledAtUtc);
        builder.Property(o => o.CancelReason).HasMaxLength(500);

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        // Relación con OrderItems (cascada para eliminación)
        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey("OrderId")
            .OnDelete(DeleteBehavior.Cascade);

        // Índices para consultas frecuentes del dashboard.
        // Todos compuestos con TenantId: el Kanban siempre filtra por restaurante,
        // así que el índice sirve mejor y de paso refuerza el aislamiento.
        builder.HasIndex(o => new { o.TenantId, o.Status });
        builder.HasIndex(o => new { o.TenantId, o.CreationAtUtc });
        builder.HasIndex(o => new { o.TenantId, o.CustomerId });
    }
}