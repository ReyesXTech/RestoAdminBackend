using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.FullName)
            .IsRequired()
            .HasMaxLength(200);

        // Mapear ValueObject PhoneNumber como owned type
        builder.OwnsOne(c => c.Phone, phone =>
        {
            phone.Property(p => p.Value)
                .HasColumnName("Phone_Value")
                .IsRequired()
                .HasMaxLength(20);

            // El teléfono deja de ser único GLOBAL (dos restaurantes pueden tener
            // al mismo cliente). El índice único compuesto (TenantId, Phone_Value)
            // se crea en la migración con SQL, porque EF no permite indexar una
            // columna de owned type junto a una del dueño desde el modelo.
            phone.HasIndex(p => p.Value);
        });

        // Mapear ValueObject Address como owned type
        builder.OwnsOne(c => c.DefaultAddress, address =>
        {
            address.Property(a => a.City).HasColumnName("Address_City").IsRequired().HasMaxLength(100);
            address.Property(a => a.Municipality).HasColumnName("Address_Municipality").IsRequired().HasMaxLength(100);
            address.Property(a => a.Street).HasColumnName("Address_Street").IsRequired().HasMaxLength(200);
            address.Property(a => a.AdditionalInfo).HasColumnName("Address_AdditionalInfo").HasMaxLength(500);
        });

        // Índice para búsquedas por nombre, siempre dentro del restaurante
        builder.HasIndex(c => new { c.TenantId, c.FullName });
    }
}