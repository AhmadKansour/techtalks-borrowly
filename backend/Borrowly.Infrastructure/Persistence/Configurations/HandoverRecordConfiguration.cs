
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class HandoverRecordConfiguration
    : IEntityTypeConfiguration<HandoverRecord>
{
    public void Configure(EntityTypeBuilder<HandoverRecord> builder)
    {
        builder.ToTable("HANDOVER_RECORD");

        // Primary Key (also Foreign Key to BorrowingRequest)
        builder.HasKey(h => h.RequestId);

        // Request Relationship
        builder.HasOne(h => h.BorrowingRequest)
            .WithOne(r => r.HandoverRecord)
            .HasForeignKey<HandoverRecord>(h => h.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        // Confirmation Dates
        builder.Property(h => h.BorrowerConfirmedAt)
            .HasColumnType("datetime2");

        builder.Property(h => h.OwnerConfirmedAt)
            .HasColumnType("datetime2");

        builder.Property(h => h.CompletedAt)
            .HasColumnType("datetime2");
    }
}
