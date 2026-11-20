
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
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(u => u.PhoneNumber)
            .IsUnique();

        // Role
        builder.Property(u => u.Role)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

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
    }
}
