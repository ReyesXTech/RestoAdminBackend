using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Infrastructure.Persistence.Configurations;

public class TokenBlacklistConfiguration : IEntityTypeConfiguration<TokenBlacklist>
{
    public void Configure(EntityTypeBuilder<TokenBlacklist> builder)
    {
        builder.ToTable("TokenBlacklist");

        builder.HasKey(x => x.Token);
        builder.Property(x => x.Token).HasMaxLength(800); // JWT puede ser largo

        builder.Property(x => x.ExpiresAtUtc).IsRequired();
        builder.Property(x => x.RevokedAtUtc).IsRequired();

        builder.HasIndex(x => x.ExpiresAtUtc);
    }
}