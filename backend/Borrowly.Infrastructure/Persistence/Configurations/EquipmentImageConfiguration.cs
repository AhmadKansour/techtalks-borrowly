
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class EquipmentImageConfiguration
    : IEntityTypeConfiguration<EquipmentImage>
{
    public void Configure(EntityTypeBuilder<EquipmentImage> builder)
    {
        builder.ToTable("EQUIPMENT_IMAGE", table =>
        {
            table.HasCheckConstraint(
                "CK_EQUIPMENT_IMAGE_DisplayOrder",
                "[DisplayOrder] >= 0");
        });

        // Primary Key
        builder.HasKey(i => i.ImageId);

        builder.Property(i => i.ImageId)
            .ValueGeneratedOnAdd();

        // Equipment Image Information
        builder.Property(i => i.EquipmentId)
            .IsRequired();

        builder.Property(i => i.ImageUrl)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(i => i.DisplayOrder)
            .IsRequired();

        builder.Property(i => i.UploadedAt)
            .IsRequired()
            .HasColumnType("datetime2");

        // Index for retrieving images by equipment
        builder.HasIndex(i => new
        {
            i.EquipmentId,
            i.DisplayOrder
        });
    }
}
