using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class BorrowingRequestsOutgoingTests(BorrowlyWebApplicationFactory factory)
{
    private const string Route = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";

    [Fact]
    public async Task Outgoing_RequiresAuthentication()
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.GetAsync($"{Route}/outgoing");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Outgoing_BlocksAdminRole()
    {
        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(
            factory, admin.AccessToken);

        var response = await adminClient.GetAsync($"{Route}/outgoing");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Outgoing_ReturnsOnlyCurrentUserRequests()
    {
        var (owner, borrower, requestId) = await SetupPendingRequestAsync();
        using var otherBorrower = await StudentAsync();

        // Another borrower creates a separate request on a different equipment.
        var otherEquipmentId = await CreateEquipmentAsync(owner.Client, "Electronics");
        var otherResp = await otherBorrower.Client.PostAsJsonAsync(Route,
            new { equipmentId = otherEquipmentId, durationDays = 3 });
        otherResp.EnsureSuccessStatusCode();

        var outgoing = (await borrower.Client.GetFromJsonAsync<BorrowingResponse[]>(
            $"{Route}/outgoing"))!;

        // Only the request created by this borrower should be present.
        Assert.Contains(outgoing, r => r.RequestId == requestId);
        Assert.DoesNotContain(outgoing, r => r.EquipmentId == otherEquipmentId);
        Assert.All(outgoing, r => Assert.Equal(borrower.Id, r.BorrowerId));
    }

    [Fact]
    public async Task Outgoing_ReturnsEmptyWhenNoRequests()
    {
        using var fresh = await StudentAsync();
        var outgoing = (await fresh.Client.GetFromJsonAsync<BorrowingResponse[]>(
            $"{Route}/outgoing"))!;
        Assert.Empty(outgoing);
    }

    [Fact]
    public async Task Outgoing_IncludesAllStatusesOrderedByRequestedAtDesc()
    {
        var (owner, borrower, pendingId) = await SetupPendingRequestAsync();
        var approvedId = await AddRequestAsync(owner.Client, borrower.Client, "Books", approve: true);
        var rejectedId = await AddRequestAsync(owner.Client, borrower.Client, "Electronics", reject: true);

        var outgoing = (await borrower.Client.GetFromJsonAsync<BorrowingResponse[]>(
            $"{Route}/outgoing"))!;

        var byId = outgoing.ToDictionary(r => r.RequestId);
        Assert.Equal("Pending", byId[pendingId].Status);
        Assert.Equal("Approved", byId[approvedId].Status);
        Assert.Equal("Rejected", byId[rejectedId].Status);

        // Sorted DESC by RequestedAt — most recent first.
        var timestamps = outgoing.Select(r => r.RequestedAt).ToList();
        Assert.Equal(timestamps.OrderByDescending(t => t), timestamps);
    }

    private async Task<(Session Owner, Session Borrower, int RequestId)> SetupPendingRequestAsync()
    {
        var owner = await StudentAsync();
        var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");
        var requestId = await CreateRequestAsync(borrower.Client, equipmentId, 5);
        return (owner, borrower, requestId);
    }

    private async Task<int> AddRequestAsync(
        HttpClient ownerClient, HttpClient borrowerClient,
        string category, bool approve = false, bool reject = false)
    {
        var equipmentId = await CreateEquipmentAsync(ownerClient, category);
        var requestId = await CreateRequestAsync(borrowerClient, equipmentId, 4);

        if (approve)
        {
            var resp = await ownerClient.PostAsJsonAsync(
                $"{Route}/{requestId}/approve", new { approvedDurationDays = 4 });
            resp.EnsureSuccessStatusCode();
        }
        else if (reject)
        {
            var resp = await ownerClient.PostAsync($"{Route}/{requestId}/reject", content: null);
            resp.EnsureSuccessStatusCode();
        }
        return requestId;
    }

    private static async Task<int> CreateRequestAsync(
        HttpClient borrowerClient, int equipmentId, int days)
    {
        var response = await borrowerClient.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = days });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!.RequestId;
    }

    private async Task<Session> StudentAsync()
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous, "Outgoing Student",
            $"outgoing-{Guid.NewGuid():N}@test.edu",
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
                Title = $"Outgoing-Test-{Guid.NewGuid():N}",
                Description = "Equipment for outgoing tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}