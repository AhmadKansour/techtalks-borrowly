using Borrowly.Application.Common.Exceptions;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Borrowly.Infrastructure.Persistence.Repositories;
using Borrowly.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Concurrency;

public class BorrowingRequestConcurrencyTests
    : IClassFixture<SqlServerTestDatabaseFixture>
{
    private readonly SqlServerTestDatabaseFixture _fixture;

    public BorrowingRequestConcurrencyTests(SqlServerTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task ConcurrentApprovals_OnSameEquipment_OnlyOneSucceeds()
    {
        // Arrange: 1 equipment + 2 pending requests from 2 borrowers.
        var (requestId1, requestId2) = await SeedTwoPendingRequestsAsync();

        // Two separate contexts -> simulates two concurrent HTTP requests.
        await using var context1 = _fixture.CreateContext();
        await using var context2 = _fixture.CreateContext();

        var request1 = await context1.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId1);
        var request2 = await context2.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId2);

        request1.Approve(7);
        request2.Approve(7);

        // Act: both SaveChanges are in flight at the same time.
        var save1 = context1.SaveChangesAsync();
        var save2 = context2.SaveChangesAsync();
        var outcomes = await Task.WhenAll(Capture(save1), Capture(save2));

        // Assert: exactly one succeeded, one failed with a unique violation.
        Assert.Equal(1, outcomes.Count(o => o is null));
        Assert.Equal(1, outcomes.Count(o => o is not null));
        Assert.IsType<DbUpdateException>(outcomes.Single(o => o is not null));
    }

    [Fact]
    public async Task ApproveAsync_SecondApproval_ThrowsDuplicateActiveBorrowingException()
    {
        // Arrange
        var (requestId1, requestId2) = await SeedTwoPendingRequestsAsync();

        await using var firstContext = _fixture.CreateContext();
        var firstRepo = new BorrowingRepository(firstContext);
        var firstRequest = await firstContext.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId1);

        await firstRepo.ApproveAsync(firstRequest, 7); // succeeds

        // Act & Assert: second approval must fail with our typed exception.
        await using var secondContext = _fixture.CreateContext();
        var secondRepo = new BorrowingRepository(secondContext);
        var secondRequest = await secondContext.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId2);

        var ex = await Assert.ThrowsAsync<DuplicateActiveBorrowingException>(
            () => secondRepo.ApproveAsync(secondRequest, 7));

        Assert.Equal(secondRequest.EquipmentId, ex.EquipmentId);
    }

    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    private static string GenerateUniquePhoneNumber()
    {
        var number = Random.Shared.NextInt64(10_000_000, 100_000_000);
        return $"+96170{number}";
    }

    private static async Task<Exception?> Capture(Task task)
    {
        try
        {
            await task;
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    private async Task<(int requestId1, int requestId2)> SeedTwoPendingRequestsAsync()
    {
        await using var context = _fixture.CreateContext();
        var uniqueId = Guid.NewGuid().ToString("N");

        var owner = new User(
            "Owner Test",
            $"owner-{uniqueId}@borrowly.test",
            "test-password-hash",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var borrower1 = new User(
            "Borrower One",
            $"borrower1-{uniqueId}@borrowly.test",
            "test-password-hash",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var borrower2 = new User(
            "Borrower Two",
            $"borrower2-{uniqueId}@borrowly.test",
            "test-password-hash",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var category = new Category($"Borrowing-{uniqueId}");

        context.Users.AddRange(owner, borrower1, borrower2);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var equipment = new Equipment(
            owner.UserId,
            category.CategoryId,
            "Borrowing Concurrency Test Equipment",
            "Equipment used for double-booking protection tests.");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request1 = new BorrowingRequest(equipment.EquipmentId, borrower1.UserId, 7);
        var request2 = new BorrowingRequest(equipment.EquipmentId, borrower2.UserId, 7);

        context.BorrowingRequests.AddRange(request1, request2);
        await context.SaveChangesAsync();

        return (request1.RequestId, request2.RequestId);
    }
}