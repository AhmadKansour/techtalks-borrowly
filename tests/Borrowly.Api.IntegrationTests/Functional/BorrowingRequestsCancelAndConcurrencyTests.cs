using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class BorrowingRequestsCancelAndConcurrencyTests(BorrowlyWebApplicationFactory factory)
{
    private const string Route = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";

    // ===================== CANCEL =====================

    [Fact]
    public async Task Cancel_PendingRequest_Succeeds()
    {
        var (_, borrower, requestId) = await SetupPendingRequestAsync();

        var response = await borrower.Client.PostAsync(
            $"{Route}/{requestId}/cancel", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Cancelled", updated.Status);
        Assert.NotNull(updated.CancelledAt);
    }

    [Fact]
    public async Task Cancel_ApprovedRequest_Succeeds()
    {
        var (owner, borrower, requestId) = await SetupPendingRequestAsync();
        var approveResp = await owner.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve", new { approvedDurationDays = 5 });
        approveResp.EnsureSuccessStatusCode();

        var response = await borrower.Client.PostAsync(
            $"{Route}/{requestId}/cancel", content: null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Cancelled", updated.Status);
    }

    [Fact]
    public async Task Cancel_RequiresBorrowerRole()
    {
        var (owner, _, requestId) = await SetupPendingRequestAsync();

        var response = await owner.Client.PostAsync(
            $"{Route}/{requestId}/cancel", content: null);

        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.Forbidden, status);
        Assert.Equal("BORROWING_NOT_BORROWER", code);
    }

    [Fact]
    public async Task Cancel_Returns404ForNonexistent()
    {
        using var borrower = await StudentAsync();

        var response = await borrower.Client.PostAsync(
            $"{Route}/2147483647/cancel", content: null);

        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.NotFound, status);
        Assert.Equal("BORROWING_NOT_FOUND", code);
    }

    [Fact]
    public async Task Cancel_RejectsHandedOverStatus()
    {
        var (owner, borrower, requestId) = await SetupPendingRequestAsync();
        var approveResp = await owner.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve", new { approvedDurationDays = 5 });
        approveResp.EnsureSuccessStatusCode();

        // Manually force to HandedOver via DB (Handover endpoint not in BOR-126 scope).
        await using (var db = factory.CreateDbContext())
        {
            var request = (await db.BorrowingRequests.FindAsync(requestId))!;
            request.MarkAsHandedOver();
            await db.SaveChangesAsync();
        }

        var response = await borrower.Client.PostAsync(
            $"{Route}/{requestId}/cancel", content: null);

        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.Conflict, status);
        Assert.Equal("BORROWING_NOT_CANCELLABLE", code);
    }

    // ===================== CONCURRENCY (DOUBLE-BOOKING) =====================

    [Fact]
    public async Task ConcurrentApprovals_OnSameEquipment_OnlyOneSucceeds()
    {
        // Arrange: one equipment, two pending requests from two borrowers.
        var owner = await StudentAsync();
        var borrower1 = await StudentAsync();
        var borrower2 = await StudentAsync();

        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");
        var requestId1 = await CreateRequestAsync(borrower1.Client, equipmentId);
        var requestId2 = await CreateRequestAsync(borrower2.Client, equipmentId);

        // Two separate authenticated clients — each triggers an independent
        // HTTP request scoped on its own DbContext.
        using var ownerClientA = BorrowlyWebApplicationFactory.CreateAuthorizedClient(
            factory, await AccessTokenForAsync(owner));
        using var ownerClientB = BorrowlyWebApplicationFactory.CreateAuthorizedClient(
            factory, await AccessTokenForAsync(owner));

        // Act: fire both approvals at the same time.
        var taskA = ownerClientA.PostAsJsonAsync(
            $"{Route}/{requestId1}/approve", new { approvedDurationDays = 5 });
        var taskB = ownerClientB.PostAsJsonAsync(
            $"{Route}/{requestId2}/approve", new { approvedDurationDays = 5 });

        var responses = await Task.WhenAll(taskA, taskB);

        try
        {
            // Assert: exactly one 200 OK, exactly one 409 Conflict.
            var statuses = responses.Select(r => (int)r.StatusCode).OrderBy(s => s).ToArray();
            Assert.Equal(new[] { 200, 409 }, statuses);

            // The failed one must be a typed double-booking error.
            var failed = responses.Single(r => r.StatusCode == HttpStatusCode.Conflict);
            var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(failed);
            Assert.Equal(409, status);
            Assert.Equal("DUPLICATE_ACTIVE_BORROWING", code);

            // DB must contain exactly one Approved request for this equipment.
            await using var db = factory.CreateDbContext();
            var approvedCount = await db.BorrowingRequests
                .CountAsync(r => r.EquipmentId == equipmentId
                    && (r.Status == Borrowly.Domain.Enums.BorrowingStatus.Approved
                        || r.Status == Borrowly.Domain.Enums.BorrowingStatus.HandedOver));
            Assert.Equal(1, approvedCount);

            var pendingCount = await db.BorrowingRequests
                .CountAsync(r => r.EquipmentId == equipmentId
                    && r.Status == Borrowly.Domain.Enums.BorrowingStatus.Pending);

            Assert.Equal(1, pendingCount);
        }
        finally
        {
            foreach (var r in responses) r.Dispose();
        }
    }

    // ===================== HELPERS =====================

    private async Task<string> AccessTokenForAsync(Session session)
    {
        // Session doesn't hold the token — re-login via factory helper using stored credentials.
        // Simpler: keep the raw token alongside the session.
        return session.Token;
    }

    private async Task<(Session Owner, Session Borrower, int RequestId)> SetupPendingRequestAsync()
    {
        var owner = await StudentAsync();
        var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");
        var requestId = await CreateRequestAsync(borrower.Client, equipmentId);
        return (owner, borrower, requestId);
    }

    private static async Task<int> CreateRequestAsync(HttpClient borrowerClient, int equipmentId)
    {
        var response = await borrowerClient.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!.RequestId;
    }

    private async Task<Session> StudentAsync()
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous, "Cancel Test Student",
            $"cancel-{Guid.NewGuid():N}@test.edu",
            $"+96179{Random.Shared.Next(100_000, 999_999)}");
        return new Session(
            auth.User.UserId,
            auth.AccessToken,
            BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, auth.AccessToken));
    }

    private async Task<int> CreateEquipmentAsync(HttpClient ownerClient, string categoryName)
    {
        await using var db = factory.CreateDbContext();
        var categoryId = await db.Categories
            .Where(c => c.Name == categoryName)
            .Select(c => c.CategoryId)
            .SingleAsync();

        var response = await ownerClient.PostAsJsonAsync(EquipmentRoute,
            new CreateEquipmentRequest
            {
                CategoryId = categoryId,
                Title = $"Cancel-Test-{Guid.NewGuid():N}",
                Description = "Equipment for cancel/concurrency tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, string Token, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}