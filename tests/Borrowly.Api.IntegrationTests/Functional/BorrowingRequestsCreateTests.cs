using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Equipment;
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class BorrowingRequestsCreateTests(BorrowlyWebApplicationFactory factory)
{
    private const string Route = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";

    [Fact]
    public async Task Create_RequiresAuthentication()
    {
        using var anonymous = factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync(Route,
            new { equipmentId = 1, durationDays = 5 });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidatesInput()
    {
        using var student = await StudentAsync();

        // Nonexistent equipment → 404
        Assert.Equal(HttpStatusCode.NotFound,
            (await student.Client.PostAsJsonAsync(Route,
                new { equipmentId = int.MaxValue, durationDays = 5 })).StatusCode);

        // durationDays = 0 → 400 (ModelState)
        using var owner = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await student.Client.PostAsJsonAsync(Route,
                new { equipmentId, durationDays = 0 })).StatusCode);

        // durationDays = 91 → 400 (ModelState)
        Assert.Equal(HttpStatusCode.BadRequest,
            (await student.Client.PostAsJsonAsync(Route,
                new { equipmentId, durationDays = 91 })).StatusCode);
    }

    [Fact]
    public async Task Create_RejectsSelfBorrowing()
    {
        using var student = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(student.Client, "Books");

        var response = await student.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });

        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.BadRequest, status);
        Assert.Equal("CANNOT_BORROW_OWN_EQUIPMENT", code);
    }

    [Fact]
    public async Task Create_RejectsUnavailableEquipment()
    {
        using var owner = await StudentAsync();
        using var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        // Force equipment into OnLoan state directly (simulates active borrowing)
        await using (var db = factory.CreateDbContext())
        {
            var equipment = (await db.Equipments.FindAsync(equipmentId))!;
            equipment.MarkAsOnLoan();
            await db.SaveChangesAsync();
        }

        var response = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });

        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal((int)HttpStatusCode.Conflict, status);
        Assert.Equal("EQUIPMENT_UNAVAILABLE", code);
    }

    [Fact]
    public async Task Create_RejectsDuplicatePendingRequest()
    {
        using var owner = await StudentAsync();
        using var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var first = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 3 });
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(second);
        Assert.Equal((int)HttpStatusCode.Conflict, status);
        Assert.Equal("DUPLICATE_PENDING_REQUEST", code);
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithLocationAndPayload()
    {
        using var owner = await StudentAsync();
        using var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var response = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Pending", created.Status);
        Assert.Equal(5, created.RequestedDurationDays);
        Assert.Equal(borrower.Id, created.BorrowerId);
        Assert.Equal(owner.Id, created.OwnerId);
        Assert.NotNull(created.RowVersion);
        Assert.NotEmpty(created.RowVersion);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains(created.RequestId.ToString(), response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Create_ConcurrentDuplicateRequests_OnlyOneSucceeds()
    {
        using var owner = await StudentAsync();
        using var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var responses = await Task.WhenAll(
            borrower.Client.PostAsJsonAsync(Route,
                new { equipmentId, durationDays = 5 }),
            borrower.Client.PostAsJsonAsync(Route,
                new { equipmentId, durationDays = 7 }));

        try
        {
            var statuses = responses
                .Select(r => (int)r.StatusCode)
                .OrderBy(s => s)
                .ToArray();

            Assert.Equal(new[] { 201, 409 }, statuses);

            var failed = responses.Single(
                r => r.StatusCode == HttpStatusCode.Conflict);

            var (status, code, _) =
                await BorrowlyWebApplicationFactory.ReadErrorAsync(failed);

            Assert.Equal(409, status);
            Assert.Equal("DUPLICATE_PENDING_REQUEST", code);

            await using var db = factory.CreateDbContext();

            var pendingCount = await db.BorrowingRequests.CountAsync(r =>
                r.EquipmentId == equipmentId
                && r.BorrowerId == borrower.Id
                && r.Status == Borrowly.Domain.Enums.BorrowingStatus.Pending);

            Assert.Equal(1, pendingCount);
        }
        finally
        {
            foreach (var response in responses)
                response.Dispose();
        }
    }

    [Fact]
    public async Task Create_AllowsNewRequestAfterCancellation()
    {
        using var owner = await StudentAsync();
        using var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var first = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var created =
            (await first.Content.ReadFromJsonAsync<BorrowingResponse>())!;

        var cancelled = await borrower.Client.PostAsync(
            $"{Route}/{created.RequestId}/cancel", content: null);

        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);

        var second = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 7 });

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
    }

    [Fact]
    public async Task Create_DatabaseRejectsDuplicatePendingRequest()
    {
        using var owner = await StudentAsync();
        using var borrower = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var first = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId, durationDays = 5 });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        await using (var db = factory.CreateDbContext())
        {
            db.BorrowingRequests.Add(
                new BorrowingRequest(equipmentId, borrower.Id, 7));

            var unitOfWork =
                new Borrowly.Infrastructure.Persistence.UnitOfWork(db);

            await Assert.ThrowsAsync<
                Borrowly.Application.Common.Exceptions.ConflictException>(
                () => unitOfWork.SaveChangesAsync());
        }

        await using var verificationDb = factory.CreateDbContext();

        Assert.Equal(1, await verificationDb.BorrowingRequests
            .CountAsync(r => r.EquipmentId == equipmentId
                && r.BorrowerId == borrower.Id
                && r.Status == Borrowly.Domain.Enums.BorrowingStatus.Pending));
    }

    [Fact]
    public async Task Incoming_ReturnsOnlyRequestsForAuthenticatedOwner()
    {
        using var ownerA = await StudentAsync();
        using var ownerB = await StudentAsync();
        using var borrower = await StudentAsync();

        var equipmentA = await CreateEquipmentAsync(ownerA.Client, "Books");
        var equipmentB = await CreateEquipmentAsync(ownerB.Client, "Books");

        var first = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId = equipmentA, durationDays = 5 });

        var second = await borrower.Client.PostAsJsonAsync(Route,
            new { equipmentId = equipmentB, durationDays = 5 });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var incomingA = await ownerA.Client
            .GetFromJsonAsync<List<BorrowingResponse>>($"{Route}/incoming");

        var incomingB = await ownerB.Client
            .GetFromJsonAsync<List<BorrowingResponse>>($"{Route}/incoming");

        Assert.Equal(equipmentA, Assert.Single(incomingA!).EquipmentId);
        Assert.Equal(equipmentB, Assert.Single(incomingB!).EquipmentId);

        var borrowerIncoming = await borrower.Client
            .GetFromJsonAsync<List<BorrowingResponse>>($"{Route}/incoming");

        Assert.Empty(borrowerIncoming!);
    }

    private async Task<Session> StudentAsync()
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous, "Borrowing Student",
            $"borrowing-{Guid.NewGuid():N}@test.edu",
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
                Title = $"Create-Test-{Guid.NewGuid():N}",
                Description = "Equipment for borrowing create tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}