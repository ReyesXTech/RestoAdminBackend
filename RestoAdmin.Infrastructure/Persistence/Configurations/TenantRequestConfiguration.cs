using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class TenantRequestConfiguration : IEntityTypeConfiguration<TenantRequest>
{
    public void Configure(EntityTypeBuilder<TenantRequest> builder)
    {
        builder.ToTable("TenantRequests");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RestaurantName).IsRequired().HasMaxLength(200);
        builder.Property(r => r.ContactName).IsRequired().HasMaxLength(200);
        builder.Property(r => r.Email).IsRequired().HasMaxLength(User.MaxEmailLength);
        builder.Property(r => r.Phone).IsRequired().HasMaxLength(20);
        builder.Property(r => r.Message).HasMaxLength(1000);
        builder.Property(r => r.RejectionReason).HasMaxLength(500);

        builder.HasIndex(r => r.Status);
        builder.HasIndex(r => r.CreatedAtUtc);
        builder.HasIndex(r => r.Email);
    }
}
