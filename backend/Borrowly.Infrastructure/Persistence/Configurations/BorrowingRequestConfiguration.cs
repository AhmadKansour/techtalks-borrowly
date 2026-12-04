
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class BorrowingRequestConfiguration
    : IEntityTypeConfiguration<BorrowingRequest>
{
    public void Configure(EntityTypeBuilder<BorrowingRequest> builder)
    {
        builder.ToTable("BORROWING_REQUEST", table =>
        {
            table.HasCheckConstraint(
                "CK_BORROWING_REQUEST_RequestedDurationDays",
                "[RequestedDurationDays] > 0");

            table.HasCheckConstraint(
                "CK_BORROWING_REQUEST_ApprovedDurationDays",
                "[ApprovedDurationDays] IS NULL OR [ApprovedDurationDays] > 0");
        });

        // Primary Key
        builder.HasKey(r => r.RequestId);

        builder.Property(r => r.RequestId)
            .ValueGeneratedOnAdd();

        // Equipment Relationship
        builder.HasOne(r => r.Equipment)
            .WithMany(e => e.BorrowingRequests)
            .HasForeignKey(r => r.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Borrower Relationship
        builder.HasOne(r => r.Borrower)
            .WithMany()
            .HasForeignKey(r => r.BorrowerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Request Status
        builder.Property(r => r.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // Duration
        builder.Property(r => r.RequestedDurationDays)
            .IsRequired();

        builder.Property(r => r.ApprovedDurationDays);

        // Request Dates
        builder.Property(r => r.RequestedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.Property(r => r.DecidedAt)
            .HasColumnType("datetime2");

        builder.Property(r => r.CancelledAt)
            .HasColumnType("datetime2");

        // Optimistic Concurrency
        builder.Property(r => r.RowVersion)
            .IsRowVersion();

        // Indexes
        builder.HasIndex(r => r.BorrowerId);

        builder.HasIndex(r => new
        {
            r.EquipmentId,
            r.Status
        });

        // Prevent more than one active borrowing per equipment.
        // Active statuses: Approved and HandedOver.
        builder.HasIndex(r => r.EquipmentId)
            .IsUnique()
            .HasFilter("[Status] IN (N'Approved', N'HandedOver')");

        // Prevent duplicate pending requests by the same borrower.
        builder.HasIndex(r => new { r.EquipmentId, r.BorrowerId })
            .HasDatabaseName("UX_BORROWING_REQUEST_Pending")
            .IsUnique()
            .HasFilter("[Status] = N'Pending'");

        // One-to-One Handover Record
        builder.HasOne(r => r.HandoverRecord)
            .WithOne(h => h.BorrowingRequest)
            .HasForeignKey<HandoverRecord>(h => h.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        // One-to-One Return Record
        builder.HasOne(r => r.ReturnRecord)
            .WithOne(ret => ret.BorrowingRequest)
            .HasForeignKey<ReturnRecord>(ret => ret.RequestId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
