
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Borrowly.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Relationships;

public class RelationshipTests
    : IClassFixture<SqlServerTestDatabaseFixture>
{
    private readonly SqlServerTestDatabaseFixture _fixture;

    public RelationshipTests(
        SqlServerTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task User_Delete_ShouldBeRestricted_WhenUserOwnsEquipment()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new User(
            "Delete Test Student",
            $"delete-user-{uniqueId}@borrowly.test",
            "test-password-hash",
            $"+961 70 {Random.Shared.Next(10_000_000, 99_999_999)}",
            UserRole.Student);

        var category = new Category($"DeleteUser-{uniqueId}");

        context.Users.Add(user);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var equipment = new Equipment(
            user.UserId,
            category.CategoryId,
            "User Delete Test Equipment",
            "Equipment used to test delete restriction.");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var userToDelete = await context.Users
            .SingleAsync(u => u.UserId == user.UserId);

        // Act
        context.Users.Remove(userToDelete);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Category_Delete_ShouldBeRestricted_WhenCategoryHasEquipment()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new User(
            "Category Delete Test",
            $"category-delete-{uniqueId}@borrowly.test",
            "test-password-hash",
            $"+961 71 {Random.Shared.Next(10_000_000, 99_999_999)}",
            UserRole.Student);

        var category = new Category($"DeleteCategory-{uniqueId}");

        context.Users.Add(user);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var equipment = new Equipment(
            user.UserId,
            category.CategoryId,
            "Category Delete Test Equipment",
            "Equipment used to test category delete restriction.");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var categoryToDelete = await context.Categories
            .SingleAsync(c => c.CategoryId == category.CategoryId);

        // Act
        context.Categories.Remove(categoryToDelete);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Equipment_Delete_ShouldBeRestricted_WhenEquipmentHasImages()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new User(
            "Equipment Image Delete Test",
            $"equipment-image-{uniqueId}@borrowly.test",
            "test-password-hash",
            $"+961 76 {Random.Shared.Next(10_000_000, 99_999_999)}",
            UserRole.Student);

        var category = new Category($"EquipmentImage-{uniqueId}");

        context.Users.Add(user);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var equipment = new Equipment(
            user.UserId,
            category.CategoryId,
            "Equipment With Image",
            "Equipment used to test image delete restriction.");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var equipmentImage = new EquipmentImage(
            equipment.EquipmentId,
            "https://borrowly.test/equipment-image.jpg",
            0);

        context.EquipmentImages.Add(equipmentImage);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        var equipmentToDelete = await context.Equipments
            .SingleAsync(e => e.EquipmentId == equipment.EquipmentId);

        // Act
        context.Equipments.Remove(equipmentToDelete);

        // Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }
}
