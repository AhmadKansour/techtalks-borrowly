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