
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class ReturnRecordConfiguration
    : IEntityTypeConfiguration<ReturnRecord>
{
    public void Configure(EntityTypeBuilder<ReturnRecord> builder)
    {
        builder.ToTable("RETURN_RECORD", table =>
        {
            table.HasCheckConstraint(
                "CK_RETURN_RECORD_DisputeReason",
                "[DisputeReason] IS NULL OR LEN([DisputeReason]) <= 500");

            table.HasCheckConstraint(
                "CK_RETURN_RECORD_ResolutionNote",
                "[ResolutionNote] IS NULL OR LEN([ResolutionNote]) <= 1000");
        });

        // Primary Key (also Foreign Key to BorrowingRequest)
        builder.HasKey(r => r.RequestId);

        // Request Relationship
        builder.HasOne(r => r.BorrowingRequest)
            .WithOne(b => b.ReturnRecord)
            .HasForeignKey<ReturnRecord>(r => r.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        // Confirmation Dates
        builder.Property(r => r.BorrowerConfirmedAt)
            .HasColumnType("datetime2");

        builder.Property(r => r.OwnerConfirmedAt)
            .HasColumnType("datetime2");

        builder.Property(r => r.CompletedAt)
            .HasColumnType("datetime2");

        // Dispute Information
        builder.Property(r => r.DisputeStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(r => r.DisputeReason)
            .HasMaxLength(500);

        // Admin Resolution
        builder.Property(r => r.ResolvedByAdminId);

        builder.HasOne(r => r.ResolvedByAdmin)
            .WithMany()
            .HasForeignKey(r => r.ResolvedByAdminId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(r => r.ResolutionNote)
            .HasMaxLength(1000);

        builder.Property(r => r.ResolvedAt)
            .HasColumnType("datetime2");

        
        // Admin Finalization
        builder.Property(r => r.FinalizedByAdminId);

        builder.HasOne(r => r.FinalizedByAdmin)
            .WithMany()
            .HasForeignKey(r => r.FinalizedByAdminId)
            .OnDelete(DeleteBehavior.Restrict);


        // Indexes
        builder.HasIndex(r => r.ResolvedByAdminId);
        builder.HasIndex(r => r.DisputeStatus);
        builder.HasIndex(r => r.FinalizedByAdminId);
    }
}
