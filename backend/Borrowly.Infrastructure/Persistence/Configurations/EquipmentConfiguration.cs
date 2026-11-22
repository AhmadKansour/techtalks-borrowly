
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.ToTable("EQUIPMENT", table =>
        {
            table.HasCheckConstraint(
                "CK_EQUIPMENT_RemovalState",
                """
                (
                    [IsRemoved] = 0
                    AND [RemovedByUserId] IS NULL
                    AND [RemovedAt] IS NULL
                    AND [RemovalReason] IS NULL
                )
                OR
                (
                    [IsRemoved] = 1
                    AND [RemovedByUserId] IS NOT NULL
                    AND [RemovedAt] IS NOT NULL
                    AND [RemovalReason] IS NOT NULL
                )
                """);
        });

        // Primary Key
        builder.HasKey(e => e.EquipmentId);

        builder.Property(e => e.EquipmentId)
            .ValueGeneratedOnAdd();

        // Owner
        builder.Property(e => e.OwnerId)
            .IsRequired();

        builder.HasOne(e => e.Owner)
            .WithMany(u => u.Equipments)
            .HasForeignKey(e => e.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Category
        builder.Property(e => e.CategoryId)
            .IsRequired();

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Equipments)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Equipment Information
        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(e => e.Description)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(e => e.AvailabilityStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Soft Delete
        builder.Property(e => e.IsRemoved)
            .IsRequired();

        builder.Property(e => e.RemovedAt)
            .HasColumnType("datetime2");

        builder.Property(e => e.RemovalReason)
            .HasMaxLength(300);

        builder.HasOne(e => e.RemovedBy)
            .WithMany()
            .HasForeignKey(e => e.RemovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.IsRemoved);

        // Audit Information
        builder.Property(e => e.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(e => e.UpdatedAt)
            .HasColumnType("datetime2");

        // Optimistic Concurrency
        builder.Property(e => e.RowVersion)
            .IsRowVersion();

        // Images
        builder.HasMany(e => e.Images)
            .WithOne(i => i.Equipment)
            .HasForeignKey(i => i.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Borrowing Requests
        builder.HasMany(e => e.BorrowingRequests)
            .WithOne(r => r.Equipment)
            .HasForeignKey(r => r.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
