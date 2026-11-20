
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.Data.SqlClient;
using Borrowly.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Constraints;

public class ConstraintTests
    : IClassFixture<SqlServerTestDatabaseFixture>
{
    private readonly SqlServerTestDatabaseFixture _fixture;

    public ConstraintTests(
        SqlServerTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task User_ShouldRejectDuplicateEmail()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");
        var email = $"duplicate-{uniqueId}@borrowly.test";

        var firstUser = new User(
            "First Test Student",
            email,
            "test-password-hash",
            "+961 70 123 456",
            UserRole.Student);

        var secondUser = new User(
            "Second Test Student",
            email,
            "test-password-hash",
            "+961 71 234 567",
            UserRole.Student);

        context.Users.Add(firstUser);
        await context.SaveChangesAsync();

        context.Users.Add(secondUser);

        // Act & Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }

    [Fact]
    public async Task Equipment_ShouldRejectNonExistingOwner()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");

        var category = new Category(
            $"FK-Test-{uniqueId}");

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var equipment = new Equipment(
            ownerId: int.MaxValue,
            categoryId: category.CategoryId,
            title: "Invalid Owner Equipment",
            description: "This record should fail because its owner does not exist.");

        context.Equipments.Add(equipment);

        // Act & Assert
        await Assert.ThrowsAsync<DbUpdateException>(
            () => context.SaveChangesAsync());
    }


[Fact]
public async Task User_ShouldRejectDuplicatePhoneNumber()
{
    // Arrange
    await using var context = _fixture.CreateContext();

    var uniqueId = Guid.NewGuid().ToString("N");
    var phoneNumber =
        $"+961 70 {Random.Shared.Next(10_000_000, 99_999_999)}";

    var firstUser = new User(
        "First Phone Test",
        $"first-{uniqueId}@borrowly.test",
        "test-password-hash",
        phoneNumber,
        UserRole.Student);

    var secondUser = new User(
        "Second Phone Test",
        $"second-{uniqueId}@borrowly.test",
        "test-password-hash",
        phoneNumber,
        UserRole.Student);

    context.Users.Add(firstUser);
    await context.SaveChangesAsync();

    context.Users.Add(secondUser);

    // Act & Assert
    await Assert.ThrowsAsync<DbUpdateException>(
        () => context.SaveChangesAsync());
}


[Fact]
public async Task Category_ShouldRejectDuplicateName()
{
    // Arrange
    await using var context = _fixture.CreateContext();

    var categoryName =
        $"Duplicate-{Guid.NewGuid():N}";

    context.Categories.Add(new Category(categoryName));
    await context.SaveChangesAsync();

    context.Categories.Add(new Category(categoryName));

    // Act & Assert
    await Assert.ThrowsAsync<DbUpdateException>(
        () => context.SaveChangesAsync());
}

[Fact]
public async Task EquipmentImage_ShouldRejectNegativeDisplayOrder()
{
    // Arrange
    await using var context = _fixture.CreateContext();

    var uniqueId = Guid.NewGuid().ToString("N");

    var user = new User(
        "Image Test Student",
        $"image-{uniqueId}@borrowly.test",
        "test-password-hash",
        "+961 71 234 567",
        UserRole.Student);

    var category = new Category($"Image-{uniqueId}");

    context.Users.Add(user);
    context.Categories.Add(category);

    await context.SaveChangesAsync();

    var equipment = new Equipment(
        user.UserId,
        category.CategoryId,
        "Image Constraint Test",
        "Equipment for image constraint testing.");

    context.Equipments.Add(equipment);
    await context.SaveChangesAsync();

    // Act & Assert
    await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
        () => Task.Run(() =>
            new EquipmentImage(
                equipment.EquipmentId,
                "https://borrowly.test/image.jpg",
                -1)));
}

[Fact]
public async Task Database_ShouldRejectNegativeImageDisplayOrder()
{
    // Arrange
    await using var context = _fixture.CreateContext();

    var uniqueId = Guid.NewGuid().ToString("N");

    var user = new User(
        "Database Image Test",
        $"db-image-{uniqueId}@borrowly.test",
        "test-password-hash",
        "+961 76 345 678",
        UserRole.Student);

    var category = new Category($"DbImage-{uniqueId}");

    context.Users.Add(user);
    context.Categories.Add(category);

    await context.SaveChangesAsync();

    var equipment = new Equipment(
        user.UserId,
        category.CategoryId,
        "Database Image Test Equipment",
        "Equipment for direct database constraint testing.");

    context.Equipments.Add(equipment);
    await context.SaveChangesAsync();

    // Act & Assert
    await Assert.ThrowsAsync<SqlException>(
        () => context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO [EQUIPMENT_IMAGE]
                ([EquipmentId], [ImageUrl], [DisplayOrder], [UploadedAt])
            VALUES
                ({equipment.EquipmentId},
                 {"https://borrowly.test/invalid-image.jpg"},
                 {-1},
                 {DateTime.UtcNow})
            """));
}

}
