using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class DraftOrderConfiguration : IEntityTypeConfiguration<DraftOrder>
{
    public void Configure(EntityTypeBuilder<DraftOrder> builder)
    {
        builder.HasKey(o => o.Id);

        builder.Property(o => o.ClientName).HasMaxLength(200);
        builder.Property(o => o.DesiredDeliveryTimeUtc);

        builder.Property(d => d.ConfirmedOrderId).IsRequired(false);
        builder.HasIndex(d => d.ConfirmedOrderId);

        // Value Objects
        builder.OwnsOne(o => o.Phone, phone =>
        {
            phone.Property(p => p.Value).HasColumnName("Phone_Value").HasMaxLength(20);
        });

        builder.OwnsOne(o => o.DeliveryAddress, address =>
        {
            address.Property(a => a.City).HasColumnName("Delivery_City").HasMaxLength(100);
            address.Property(a => a.Municipality).HasColumnName("Delivery_Municipality").HasMaxLength(100);
            address.Property(a => a.MainStreet).HasColumnName("Delivery_MainStreet").HasMaxLength(200);
            address.Property(a => a.Street1).HasColumnName("Delivery_Street1").HasMaxLength(200);
            address.Property(a => a.Street2).HasColumnName("Delivery_Street2").HasMaxLength(200);
            address.Property(a => a.HouseNumber).HasColumnName("Delivery_HouseNumber").HasMaxLength(50);
            address.Property(a => a.ApartmentNumber).HasColumnName("Delivery_ApartmentNumber").HasMaxLength(50);
            address.Property(a => a.AdditionalInfo).HasColumnName("Delivery_AdditionalInfo").HasMaxLength(500);
        });

        // Relación con items (owned collection)
        builder.OwnsMany(o => o.Items, item =>
        {
            item.WithOwner().HasForeignKey("DraftOrderId");
            item.HasKey("DraftOrderId", "ProductId");
            item.Property(i => i.ProductName).HasMaxLength(200).IsRequired();
            item.Property(i => i.Quantity).IsRequired();
            item.OwnsOne(i => i.UnitPrice, money =>
            {
                money.Property(m => m.Amount).HasColumnName("UnitPriceAmount").HasPrecision(18, 2);
                money.Property(m => m.Currency)
                             .HasColumnName("UnitPriceCurrency")
                             .HasConversion<string>()
                             .HasMaxLength(3);
            });
        });

        builder.Ignore(o => o.IsComplete);
    }
}