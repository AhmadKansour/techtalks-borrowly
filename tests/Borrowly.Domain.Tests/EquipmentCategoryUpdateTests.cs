using Borrowly.Domain.Entities;

namespace Borrowly.Domain.Tests;

public sealed class EquipmentCategoryUpdateTests
{
    [Fact]
    public void UpdateDetails_ChangesCategoryAndPreservesOwnershipAndCreationDate()
    {
        var equipment = new Equipment(7, 1, "Old", "Description");
        var createdAt = equipment.CreatedAt;

        equipment.UpdateDetails(" New ", " Updated ", 2);

        Assert.Equal(2, equipment.CategoryId);
        Assert.Equal("New", equipment.Title);
        Assert.Equal("Updated", equipment.Description);
        Assert.Equal(7, equipment.OwnerId);
        Assert.Equal(createdAt, equipment.CreatedAt);
        Assert.NotNull(equipment.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_WithInvalidCategory_PreservesExistingDetails()
    {
        var equipment = new Equipment(7, 1, "Old", "Description");

        Assert.Throws<ArgumentOutOfRangeException>(() => equipment.UpdateDetails("New", "Updated", 0));

        Assert.Equal(1, equipment.CategoryId);
        Assert.Equal("Old", equipment.Title);
        Assert.Null(equipment.UpdatedAt);
    }
}
