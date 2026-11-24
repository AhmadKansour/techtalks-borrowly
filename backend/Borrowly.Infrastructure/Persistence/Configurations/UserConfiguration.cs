using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("USER");

        // Primary Key
        builder.HasKey(u => u.UserId);

        builder.Property(u => u.UserId)
            .ValueGeneratedOnAdd();

        // Basic Information
        builder.Property(u => u.FullName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Email)
            .IsRequired()
            .HasMaxLength(254);

        builder.HasIndex(u => u.Email)
            .IsUnique();

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(u => u.PhoneNumber)
            .IsRequired(false)
            .HasMaxLength(30);

        builder.HasIndex(u => u.PhoneNumber)
            .IsUnique()
            .HasFilter("[PhoneNumber] IS NOT NULL");

        builder.Property(u => u.AuthProvider)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(Borrowly.Domain.Enums.AuthProvider.Local);

        builder.Property(u => u.ExternalProviderId)
            .HasMaxLength(200);

        builder.HasIndex(u => new { u.AuthProvider, u.ExternalProviderId })
            .IsUnique()
            .HasFilter("[ExternalProviderId] IS NOT NULL");

        // Role
        builder.Property(u => u.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Email Verification & Account Security
        builder.Property(u => u.IsEmailVerified)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(u => u.EmailVerifiedAt)
            .HasColumnType("datetime2");

        builder.Property(u => u.SecurityStamp)
            .IsRequired()
            .HasMaxLength(64)
            .HasDefaultValue("");

        builder.Property(u => u.FailedLoginAttempts)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(u => u.LockoutEnd)
            .HasColumnType("datetime2");

        // Suspension Information
        builder.Property(u => u.IsSuspended)
            .IsRequired();

        builder.Property(u => u.SuspensionReason)
            .HasMaxLength(300);

        builder.Property(u => u.SuspendedAt)
            .HasColumnType("datetime2");

        builder.HasOne(u => u.SuspendedBy)
            .WithMany()
            .HasForeignKey(u => u.SuspendedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Soft Delete Information
        builder.Property(u => u.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(u => u.DeletedAt)
            .HasColumnType("datetime2");

        builder.HasOne(u => u.DeletedBy)
            .WithMany()
            .HasForeignKey(u => u.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(u => u.IsDeleted);

        // Audit Information
        builder.Property(u => u.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(u => u.UpdatedAt)
            .HasColumnType("datetime2");

        // Relationships
        builder.HasMany(u => u.Equipments)
            .WithOne(e => e.Owner)
            .HasForeignKey(e => e.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.RefreshTokens)
            .WithOne(rt => rt.User)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.VerificationCodes)
            .WithOne(vc => vc.User)
            .HasForeignKey(vc => vc.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
