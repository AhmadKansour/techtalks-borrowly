
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Borrowly.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("CATEGORY");

        // Primary Key
        builder.HasKey(c => c.CategoryId);

        builder.Property(c => c.CategoryId)
            .ValueGeneratedOnAdd();

        // Category Name
        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(60);

        // Unique Category Name
        builder.HasIndex(c => c.Name)
            .IsUnique();

        // Relationships
        builder.HasMany(c => c.Equipments)
            .WithOne(e => e.Category)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
