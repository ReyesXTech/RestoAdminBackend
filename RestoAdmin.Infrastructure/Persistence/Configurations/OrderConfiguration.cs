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

        // Mapear ValueObject Address como owned type
        builder.OwnsOne(o => o.DeliveryAddress, address =>
        {
            address.Property(a => a.City).HasColumnName("Delivery_City").IsRequired().HasMaxLength(100);
            address.Property(a => a.Municipality).HasColumnName("Delivery_Municipality").IsRequired().HasMaxLength(100);
            address.Property(a => a.MainStreet).HasColumnName("Delivery_MainStreet").IsRequired().HasMaxLength(200);
            address.Property(a => a.Street1).HasColumnName("Delivery_Street1").IsRequired().HasMaxLength(200);
            address.Property(a => a.Street2).HasColumnName("Delivery_Street2").HasMaxLength(200);
            address.Property(a => a.HouseNumber).HasColumnName("Delivery_HouseNumber").IsRequired().HasMaxLength(50);
            address.Property(a => a.ApartmentNumber).HasColumnName("Delivery_ApartmentNumber").HasMaxLength(50);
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

        builder.Property(o => o.OrderTimeUtc)
            .IsRequired();

        builder.Property(o => o.DesiredDeliveryTimeUtc)
            .IsRequired();

        builder.Property(o => o.ReadyTimeUtc);
        builder.Property(o => o.CanceledTimeUtc);
        builder.Property(o => o.CancelReason).HasMaxLength(500);

        builder.Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        // Relación con OrderItems (cascada para eliminación)
        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey("OrderId")
            .OnDelete(DeleteBehavior.Cascade);

        // Índices para consultas frecuentes del dashboard
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.OrderTimeUtc);
        builder.HasIndex(o => o.CustomerId);
    }
}