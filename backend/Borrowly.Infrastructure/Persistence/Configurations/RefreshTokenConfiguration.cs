using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("REFRESH_TOKEN");

        builder.HasKey(rt => rt.RefreshTokenId);

        builder.Property(rt => rt.RefreshTokenId)
            .ValueGeneratedOnAdd();

        builder.Property(rt => rt.UserId)
            .IsRequired();

        builder.Property(rt => rt.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.HasIndex(rt => rt.TokenHash)
            .IsUnique();

        builder.Property(rt => rt.ExpiresAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(rt => rt.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(rt => rt.CreatedByIp)
            .HasMaxLength(45);

        builder.Property(rt => rt.UserAgent)
            .HasMaxLength(300);

        builder.Property(rt => rt.RevokedAt)
            .IsConcurrencyToken()
            .HasColumnType("datetime2");

        builder.Property(rt => rt.RevokedReason)
            .HasMaxLength(200);

        builder.Property(rt => rt.ReplacedByTokenHash)
            .HasMaxLength(128);

        builder.HasIndex(rt => new { rt.UserId, rt.RevokedAt });
    }
}
