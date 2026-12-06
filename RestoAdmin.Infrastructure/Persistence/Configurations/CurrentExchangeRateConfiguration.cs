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

        // Antes: Id fijo "000...001" y singleton global.
        // Ahora: una fila por restaurante, garantizada por este índice único.
        builder.HasIndex(r => r.TenantId).IsUnique();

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