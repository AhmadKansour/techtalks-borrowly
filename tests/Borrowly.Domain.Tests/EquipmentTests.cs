
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Tests;

public class EquipmentTests
{
    [Fact]
    public void Constructor_WithValidData_CreatesAvailableEquipment()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Dell laptop");

        Assert.Equal(1, equipment.OwnerId);
        Assert.Equal(2, equipment.CategoryId);
        Assert.Equal("Laptop", equipment.Title);
        Assert.Equal("Dell laptop", equipment.Description);
        Assert.Equal(AvailabilityStatus.Available, equipment.AvailabilityStatus);
        Assert.False(equipment.IsRemoved);
        Assert.True(equipment.CreatedAt > DateTime.MinValue);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(-1, 2)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void Constructor_WithInvalidIds_ThrowsException(
        int ownerId,
        int categoryId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Equipment(ownerId, categoryId, "Laptop", "Description"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidTitle_ThrowsException(string? title)
    {
        Assert.Throws<ArgumentException>(
            () => new Equipment(1, 2, title!, "Description"));
    }

    [Fact]
    public void Constructor_WithTitleLongerThan120Characters_ThrowsException()
    {
        var title = new string('A', 121);

        Assert.Throws<ArgumentException>(
            () => new Equipment(1, 2, title, "Description"));
    }

    [Fact]
    public void Constructor_WithDescriptionLongerThan2000Characters_ThrowsException()
    {
        var description = new string('A', 2001);

        Assert.Throws<ArgumentException>(
            () => new Equipment(1, 2, "Laptop", description));
    }

    [Fact]
    public void UpdateDetails_WithValidData_UpdatesEquipment()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Old description");

        equipment.UpdateDetails("Gaming Laptop", "New description");

        Assert.Equal("Gaming Laptop", equipment.Title);
        Assert.Equal("New description", equipment.Description);
        Assert.NotNull(equipment.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_WithInvalidTitle_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        Assert.Throws<ArgumentException>(
            () => equipment.UpdateDetails(" ", "New description"));
    }

    [Fact]
    public void Remove_WithValidData_SoftDeletesEquipment()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        equipment.Remove(3, "Equipment is damaged");

        Assert.True(equipment.IsRemoved);
        Assert.Equal(3, equipment.RemovedByUserId);
        Assert.Equal("Equipment is damaged", equipment.RemovalReason);
        Assert.NotNull(equipment.RemovedAt);
        Assert.NotNull(equipment.UpdatedAt);
    }

    [Fact]
    public void Remove_WithInvalidActorId_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        Assert.Throws<ArgumentOutOfRangeException>(
            () => equipment.Remove(0, "Damaged"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Remove_WithoutReason_ThrowsException(string? reason)
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        Assert.Throws<ArgumentException>(
            () => equipment.Remove(3, reason!));
    }

    [Fact]
    public void Remove_WithReasonLongerThan300Characters_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");
        var reason = new string('A', 301);

        Assert.Throws<ArgumentException>(
            () => equipment.Remove(3, reason));
    }

    [Fact]
    public void Remove_WhenAlreadyRemoved_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");
        equipment.Remove(3, "Damaged");

        Assert.Throws<InvalidOperationException>(
            () => equipment.Remove(3, "Another reason"));
    }

    [Fact]
    public void Remove_WhenEquipmentIsOnLoan_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        equipment.MarkAsOnLoan();

        Assert.Equal(
            AvailabilityStatus.OnLoan,
            equipment.AvailabilityStatus);

        Assert.Throws<InvalidOperationException>(
            () => equipment.Remove(3, "Damaged"));

        Assert.False(equipment.IsRemoved);
    }

    [Fact]
    public void RemoveByAdmin_WithValidData_SoftDeletesEquipment()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        equipment.RemoveByAdmin(3, "Administrative removal");

        Assert.True(equipment.IsRemoved);
        Assert.Equal(3, equipment.RemovedByUserId);
        Assert.Equal("Administrative removal", equipment.RemovalReason);
        Assert.NotNull(equipment.RemovedAt);
        Assert.NotNull(equipment.UpdatedAt);
    }

    [Fact]
    public void RemoveByAdmin_WhenEquipmentIsOnLoan_RemovesEquipment()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        equipment.MarkAsOnLoan();

        equipment.RemoveByAdmin(3, "Policy violation");

        Assert.True(equipment.IsRemoved);
        Assert.Equal(3, equipment.RemovedByUserId);
        Assert.Equal("Policy violation", equipment.RemovalReason);
        Assert.NotNull(equipment.RemovedAt);

        // Administrative removal does not change the borrowing status.
        Assert.Equal(
            AvailabilityStatus.OnLoan,
            equipment.AvailabilityStatus);
    }

    [Fact]
    public void RemoveByAdmin_WithInvalidActorId_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        Assert.Throws<ArgumentOutOfRangeException>(
            () => equipment.RemoveByAdmin(0, "Policy violation"));

        Assert.False(equipment.IsRemoved);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RemoveByAdmin_WithoutReason_ThrowsException(string? reason)
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");

        Assert.Throws<ArgumentException>(
            () => equipment.RemoveByAdmin(3, reason!));

        Assert.False(equipment.IsRemoved);
    }

    [Fact]
    public void RemoveByAdmin_WithReasonLongerThan300Characters_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");
        var reason = new string('A', 301);

        Assert.Throws<ArgumentException>(
            () => equipment.RemoveByAdmin(3, reason));

        Assert.False(equipment.IsRemoved);
    }

    [Fact]
    public void RemoveByAdmin_WhenAlreadyRemoved_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");
        equipment.RemoveByAdmin(3, "Policy violation");

        Assert.Throws<InvalidOperationException>(
            () => equipment.RemoveByAdmin(4, "Another reason"));
    }

    [Fact]
    public void UpdateDetails_WhenEquipmentIsRemoved_ThrowsException()
    {
        var equipment = new Equipment(1, 2, "Laptop", "Description");
        equipment.Remove(3, "Damaged");

        Assert.Throws<InvalidOperationException>(
            () => equipment.UpdateDetails("New title", "New description"));
    }
}
