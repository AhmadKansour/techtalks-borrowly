using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("NOTIFICATION");

        builder.HasKey(n => n.NotificationId);

        builder.Property(n => n.NotificationId)
            .ValueGeneratedOnAdd();

        builder.Property(n => n.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(40);

        builder.Property(n => n.Title)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(n => n.Message)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(n => n.RelatedEntityType)
            .HasMaxLength(60);

        builder.Property(n => n.IsRead)
            .IsRequired();

        builder.Property(n => n.ReadAt)
            .HasColumnType("datetime2");

        builder.Property(n => n.CreatedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        builder.HasOne(n => n.RecipientUser)
            .WithMany()
            .HasForeignKey(n => n.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(n => n.SenderUser)
            .WithMany()
            .HasForeignKey(n => n.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(n => new { n.RecipientUserId, n.IsRead, n.CreatedAt });
    }
}
