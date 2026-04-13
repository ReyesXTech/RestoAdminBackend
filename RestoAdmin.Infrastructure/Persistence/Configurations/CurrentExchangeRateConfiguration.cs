using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class CurrentExchangeRateConfiguration : IEntityTypeConfiguration<CurrentExchangeRate>
{
    public void Configure(EntityTypeBuilder<CurrentExchangeRate> builder)
    {
        builder.ToTable("CurrentExchangeRates");

        builder.HasKey(r => r.Id);

        // 🔒 Singleton lógico: forzar un solo registro con Id fijo
        builder.Property(r => r.Id)
            .HasDefaultValue(Guid.Parse("00000000-0000-0000-0000-000000000001"));

        builder.HasIndex(r => r.Id).IsUnique();

        // Mapear ValueObject ExchangeRate como owned type
        builder.OwnsOne(r => r.Rates, rates =>
        {
            rates.Property(r => r.UsdToCup)
                .HasColumnName("UsdToCup")
                .IsRequired()
                .HasColumnType("decimal(18,4)");

            rates.Property(r => r.EurToCup)
                .HasColumnName("EurToCup")
                .IsRequired()
                .HasColumnType("decimal(18,4)");

            rates.Property(r => r.LastUpdatedUtc)
                .HasColumnName("LastUpdatedUtc")
                .IsRequired();
        });
    }
}