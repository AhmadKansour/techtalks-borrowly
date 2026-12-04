using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class BorrowingRequestsDecisionTests(BorrowlyWebApplicationFactory factory)
{
    private const string Route = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";

    // ===================== APPROVE =====================

    [Fact]
    public async Task Approve_RequiresAuthentication()
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync(
            $"{Route}/1/approve", new { approvedDurationDays = 5 });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Approve_RequiresStudentOwnerRole()
    {
        var (owner, borrower, requestId) = await SetupPendingRequestAsync();

        // Non-owner student → 403 with BORROWING_NOT_OWNER
        var resp = await borrower.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve", new { approvedDurationDays = 5 });
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(resp);
        Assert.Equal((int)HttpStatusCode.Forbidden, status);
        Assert.Equal("BORROWING_NOT_OWNER", code);

        // Admin blocked by controller [Authorize(Roles="Student")] → 403
        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(
            factory, admin.AccessToken);
        var adminResp = await adminClient.PostAsJsonAsync(
            $"{Route}/{requestId}/approve", new { approvedDurationDays = 5 });
        Assert.Equal(HttpStatusCode.Forbidden, adminResp.StatusCode);
    }

    [Fact]
    public async Task Approve_Returns404ForNonexistent()
    {
        var (owner, _, _) = await SetupPendingRequestAsync();
        var response = await owner.Client.PostAsJsonAsync(
            $"{Route}/2147483647/approve", new { approvedDurationDays = 5 });
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.NotFound, status);
        Assert.Equal("BORROWING_NOT_FOUND", code);
    }

    [Fact]
    public async Task Approve_ValidatesDurationRange()
    {
        var (owner, _, requestId) = await SetupPendingRequestAsync();

        Assert.Equal(HttpStatusCode.BadRequest,
            (await owner.Client.PostAsJsonAsync(
                $"{Route}/{requestId}/approve", new { approvedDurationDays = 0 })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await owner.Client.PostAsJsonAsync(
                $"{Route}/{requestId}/approve", new { approvedDurationDays = 91 })).StatusCode);
    }

    [Fact]
    public async Task Approve_SucceedsAndBlocksSubsequentApproval()
    {
        var (owner, _, requestId) = await SetupPendingRequestAsync();

        var response = await owner.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve", new { approvedDurationDays = 7 });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Approved", updated.Status);
        Assert.Equal(7, updated.ApprovedDurationDays);
        Assert.NotNull(updated.DecidedAt);

        // Second approve → 409 (not Pending)
        var again = await owner.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve", new { approvedDurationDays = 3 });
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(again);
        Assert.Equal((int)HttpStatusCode.Conflict, status);
        Assert.Equal("BORROWING_NOT_PENDING", code);
    }

    [Fact]
    public async Task Approve_RejectsUnavailableEquipment()
    {
        var (owner, borrower, requestId) = await SetupPendingRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        await using (var db = factory.CreateDbContext())
        {
            var request = await db.BorrowingRequests
                .Include(r => r.Equipment)
                .SingleAsync(r => r.RequestId == requestId);

            request.Equipment.MarkAsOnLoan();
            await db.SaveChangesAsync();
        }

        var response = await owner.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve",
            new { approvedDurationDays = 5 });

        var (status, code, _) =
            await BorrowlyWebApplicationFactory.ReadErrorAsync(response);

        Assert.Equal(409, status);
        Assert.Equal("EQUIPMENT_UNAVAILABLE", code);

        await using var verificationDb = factory.CreateDbContext();

        var persisted = await verificationDb.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal(
            Borrowly.Domain.Enums.BorrowingStatus.Pending,
            persisted.Status);
    }

    [Fact]
    public async Task Approve_RejectsRemovedEquipment()
    {
        var (owner, borrower, requestId) = await SetupPendingRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        int equipmentId;

        await using (var db = factory.CreateDbContext())
        {
            equipmentId = await db.BorrowingRequests
                .Where(r => r.RequestId == requestId)
                .Select(r => r.EquipmentId)
                .SingleAsync();
        }

        var removed = await owner.Client.DeleteAsync(
            $"{EquipmentRoute}/{equipmentId}");

        removed.EnsureSuccessStatusCode();

        var response = await owner.Client.PostAsJsonAsync(
            $"{Route}/{requestId}/approve",
            new { approvedDurationDays = 5 });

        var (status, code, _) =
            await BorrowlyWebApplicationFactory.ReadErrorAsync(response);

        Assert.Equal(409, status);
        Assert.Equal("EQUIPMENT_UNAVAILABLE", code);

        await using var verificationDb = factory.CreateDbContext();

        var persisted = await verificationDb.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal(
            Borrowly.Domain.Enums.BorrowingStatus.Pending,
            persisted.Status);
    }

    // ===================== REJECT =====================

    [Fact]
    public async Task Reject_SucceedsAndBlocksSubsequentReject()
    {
        var (owner, _, requestId) = await SetupPendingRequestAsync();

        var response = await owner.Client.PostAsync($"{Route}/{requestId}/reject", content: null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Rejected", updated.Status);
        Assert.NotNull(updated.DecidedAt);

        var again = await owner.Client.PostAsync($"{Route}/{requestId}/reject", content: null);
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(again);
        Assert.Equal((int)HttpStatusCode.Conflict, status);
        Assert.Equal("BORROWING_NOT_PENDING", code);
    }

    [Fact]
    public async Task Reject_RequiresOwnerRole()
    {
        var (_, borrower, requestId) = await SetupPendingRequestAsync();
        var response = await borrower.Client.PostAsync(
            $"{Route}/{requestId}/reject", content: null);
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.Forbidden, status);
        Assert.Equal("BORROWING_NOT_OWNER", code);
    }

    [Fact]
    public async Task Reject_Returns404ForNonexistent()
    {
        var (owner, _, _) = await SetupPendingRequestAsync();
        var response = await owner.Client.PostAsync(
            $"{Route}/2147483647/reject", content: null);
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.NotFound, status);
        Assert.Equal("BORROWING_NOT_FOUND", code);
    }

    // ===================== HELPERS =====================

    private async Task<(Session Owner, Session Borrower, int RequestId)> SetupPendingRequestAsync()
    {
        var owner = await StudentAsync();
        var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var response = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });
        response.EnsureSuccessStatusCode();
        var created = (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        return (owner, borrower, created.RequestId);
    }

    private async Task<Session> StudentAsync()
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous, "Decision Test Student",
            $"decision-{Guid.NewGuid():N}@test.edu",
            $"+96179{Random.Shared.Next(100_000, 999_999)}");
        return new Session(auth.User.UserId,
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
                Title = $"Decision-Test-{Guid.NewGuid():N}",
                Description = "Equipment for borrowing decision tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}