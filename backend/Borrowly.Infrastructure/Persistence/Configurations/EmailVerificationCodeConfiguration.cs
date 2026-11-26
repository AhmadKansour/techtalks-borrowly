using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class EmailVerificationCodeConfiguration : IEntityTypeConfiguration<EmailVerificationCode>
{
    public void Configure(EntityTypeBuilder<EmailVerificationCode> builder)
    {
        builder.ToTable("EMAIL_VERIFICATION_CODE");

        builder.HasKey(vc => vc.VerificationCodeId);

        builder.Property(vc => vc.VerificationCodeId)
            .ValueGeneratedOnAdd();

        builder.Property(vc => vc.UserId)
            .IsRequired();

        builder.Property(vc => vc.CodeHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(vc => vc.Purpose)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(vc => vc.ExpiresAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(vc => vc.AttemptCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(vc => vc.MaxAttempts)
            .IsRequired()
            .HasDefaultValue(5);

        builder.Property(vc => vc.IsUsed)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(vc => vc.UsedAt)
            .HasColumnType("datetime2");

        builder.Property(vc => vc.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.HasIndex(vc => new { vc.UserId, vc.Purpose, vc.IsUsed });
    }
}
