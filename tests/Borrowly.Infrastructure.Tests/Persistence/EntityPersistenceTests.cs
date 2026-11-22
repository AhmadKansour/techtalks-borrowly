
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Borrowly.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Persistence;

public class EntityPersistenceTests
    : IClassFixture<SqlServerTestDatabaseFixture>
{
    private readonly SqlServerTestDatabaseFixture _fixture;

    public EntityPersistenceTests(
        SqlServerTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    // Generate a unique Lebanese-format phone number for each test.
    // This prevents collisions with the database's unique phone index.
private static string GenerateUniquePhoneNumber()
{
    var number = Random.Shared.NextInt64(
        10_000_000,
        100_000_000);

    return $"+96170{number}";
}

    [Fact]
    public async Task Equipment_ShouldBeSavedAndRetrievedWithOwnerAndCategory()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");
        var phoneNumber = GenerateUniquePhoneNumber();

        var user = new User(
            fullName: "Borrowly Test Student",
            email: $"student-{uniqueId}@borrowly.test",
            passwordHash: "test-password-hash",
            phoneNumber: phoneNumber,
            role: UserRole.Student);

        var category = new Category(
            $"Test-Category-{uniqueId}");

        context.Users.Add(user);
        context.Categories.Add(category);

        await context.SaveChangesAsync();

        var equipment = new Equipment(
            ownerId: user.UserId,
            categoryId: category.CategoryId,
            title: "Test Laptop",
            description: "Laptop created for database integration testing.");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var equipmentId = equipment.EquipmentId;

        // Act
        context.ChangeTracker.Clear();

        var savedEquipment = await context.Equipments
            .Include(e => e.Owner)
            .Include(e => e.Category)
            .SingleAsync(e => e.EquipmentId == equipmentId);

        // Assert
        Assert.True(savedEquipment.EquipmentId > 0);

        Assert.Equal("Test Laptop", savedEquipment.Title);

        Assert.Equal(
            AvailabilityStatus.Available,
            savedEquipment.AvailabilityStatus);

        Assert.False(savedEquipment.IsRemoved);

        Assert.Equal(
            user.Email,
            savedEquipment.Owner.Email);

        Assert.Equal(
            new string(phoneNumber.Where(char.IsDigit).ToArray()),
            savedEquipment.Owner.PhoneNumber);

        Assert.Equal(
            category.Name,
            savedEquipment.Category.Name);

        Assert.True(savedEquipment.OwnerId > 0);
        Assert.True(savedEquipment.CategoryId > 0);

        Assert.NotNull(savedEquipment.RowVersion);
        Assert.Equal(8, savedEquipment.RowVersion.Length);
    }

    [Fact]
    public async Task Equipment_ShouldRejectConcurrentUpdate_WhenRowVersionIsStale()
    {
        // Arrange
        await using var setupContext = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new User(
            "Concurrency Test Student",
            $"concurrency-{uniqueId}@borrowly.test",
            "test-password-hash",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var category = new Category(
            $"Concurrency-Category-{uniqueId}");

        setupContext.Users.Add(user);
        setupContext.Categories.Add(category);
        await setupContext.SaveChangesAsync();

        var equipment = new Equipment(
            user.UserId,
            category.CategoryId,
            "Original Laptop",
            "Original description");

        setupContext.Equipments.Add(equipment);
        await setupContext.SaveChangesAsync();

        var equipmentId = equipment.EquipmentId;

        // Two separate contexts load the same record.
        await using var firstContext = _fixture.CreateContext();
        await using var secondContext = _fixture.CreateContext();

        var firstCopy = await firstContext.Equipments
            .SingleAsync(e => e.EquipmentId == equipmentId);

        var secondCopy = await secondContext.Equipments
            .SingleAsync(e => e.EquipmentId == equipmentId);

        // Act: First update succeeds.
        firstCopy.UpdateDetails(
            "Updated by First User",
            "First user's update");

        await firstContext.SaveChangesAsync();

        // Second update uses the old RowVersion.
        secondCopy.UpdateDetails(
            "Updated by Second User",
            "Second user's outdated update");

        // Assert
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => secondContext.SaveChangesAsync());
    }

    [Fact]
    public async Task Equipment_ShouldBeSoftDeleted_AndRemainInDatabase()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        var uniqueId = Guid.NewGuid().ToString("N");

        var user = new User(
            "Soft Delete Test Student",
            $"softdelete-{uniqueId}@borrowly.test",
            "test-password-hash",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var category = new Category(
            $"SoftDelete-Category-{uniqueId}");

        context.Users.Add(user);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var equipment = new Equipment(
            user.UserId,
            category.CategoryId,
            "Equipment To Remove",
            "Testing soft deletion");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var equipmentId = equipment.EquipmentId;
        var removalReason = "No longer available";

        // Act
        equipment.Remove(user.UserId, removalReason);
        await context.SaveChangesAsync();

        context.ChangeTracker.Clear();

        // Verify that the record remains in the database.
        var removedEquipment = await context.Equipments
            .IgnoreQueryFilters()
            .SingleAsync(e => e.EquipmentId == equipmentId);

        // Assert
        Assert.True(removedEquipment.IsRemoved);

        Assert.Equal(
            user.UserId,
            removedEquipment.RemovedByUserId);

        Assert.NotNull(removedEquipment.RemovedAt);

        Assert.Equal(
            removalReason,
            removedEquipment.RemovalReason);

        // TODO: Add a separate test for automatic filtering
        // if the team adopts a global soft-delete query filter.
    }
}
