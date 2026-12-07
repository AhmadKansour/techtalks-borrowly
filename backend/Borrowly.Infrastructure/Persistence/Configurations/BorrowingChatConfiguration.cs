using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class BorrowingChatConfiguration : IEntityTypeConfiguration<BorrowingChat>
{
    public void Configure(EntityTypeBuilder<BorrowingChat> builder)
    {
        builder.ToTable("BORROWING_CHAT");

        builder.HasKey(c => c.RequestId);

        builder.HasOne(c => c.BorrowingRequest)
            .WithOne()
            .HasForeignKey<BorrowingChat>(c => c.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(c => c.AdminReviewReason)
            .HasMaxLength(500);

        builder.Property(c => c.BlockReason)
            .HasMaxLength(500);

        builder.Property(c => c.AdminReviewRequestedAt)
            .HasColumnType("datetime2");

        builder.Property(c => c.BlockedAt)
            .HasColumnType("datetime2");

        builder.Property(c => c.DeletedAt)
            .HasColumnType("datetime2");

        builder.Property(c => c.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.HasIndex(c => new { c.IsAdminReviewRequested, c.IsDeleted });
    }
}
