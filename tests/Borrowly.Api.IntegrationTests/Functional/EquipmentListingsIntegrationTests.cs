using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Equipment;
using Borrowly.Domain.Entities;
using Borrowly.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class EquipmentListingsIntegrationTests(BorrowlyWebApplicationFactory factory)
{
    private const string EquipmentRoute = "/api/v1/equipment";
    private const string CategoriesRoute = "/api/v1/categories";

    [Fact]
    public async Task OpenApi_DocumentsEquipmentAndCategoryEndpoints()
    {
        using var client = factory.CreateClient();
        using var document = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var paths = document.RootElement.GetProperty("paths");
        var equipment = paths.GetProperty(EquipmentRoute);
        var details = paths.GetProperty(EquipmentRoute + "/{id}");
        var create = equipment.GetProperty("post");
        var update = details.GetProperty("put");

        Assert.True(create.TryGetProperty("requestBody", out _));
        Assert.True(create.GetProperty("responses").TryGetProperty("201", out _));
        Assert.True(update.TryGetProperty("requestBody", out _));
        Assert.True(update.GetProperty("responses").TryGetProperty("409", out _));
        Assert.True(details.GetProperty("get").GetProperty("responses").TryGetProperty("404", out _));
        Assert.True(details.GetProperty("delete").GetProperty("responses").TryGetProperty("204", out _));
        Assert.True(paths.GetProperty(EquipmentRoute + "/mine").TryGetProperty("get", out _));
        Assert.True(paths.GetProperty(CategoriesRoute).TryGetProperty("get", out _));
        Assert.Contains(equipment.GetProperty("get").GetProperty("parameters").EnumerateArray(),
            parameter => string.Equals(parameter.GetProperty("name").GetString(), "pageSize", StringComparison.OrdinalIgnoreCase));
        Assert.True(create.GetProperty("security")[0].TryGetProperty("Bearer", out _));
        Assert.Equal("bearer", document.RootElement.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("Bearer").GetProperty("scheme").GetString());


            var login = paths.GetProperty("/api/auth/login")
                .GetProperty("post");

            Assert.True(
                !login.TryGetProperty("security", out var security) ||
                security.GetArrayLength() == 0);
    }

    [Fact]
    public async Task Categories_AreSeededSortedAndIdempotent()
    {
        using var student = await StudentAsync();
        var categories = (await student.Client.GetFromJsonAsync<CategoryResponse[]>(CategoriesRoute))!;
        Assert.Equal(10, categories.Count(category => Defaults.Contains(category.Name)));
        Assert.Equal(categories.OrderBy(category => category.Name, StringComparer.OrdinalIgnoreCase), categories);

        await using var db = factory.CreateDbContext();
        var other = await db.Categories.SingleAsync(category => category.Name == "Other");
        db.Categories.Remove(other);
        var custom = new Category($"Custom {Guid.NewGuid():N}");
        db.Categories.Add(custom);
        await db.SaveChangesAsync();

        await DatabaseSeeder.SeedCategoriesAsync(db);
        await DatabaseSeeder.SeedCategoriesAsync(db);

        var names = await db.Categories.Select(category => category.Name).ToListAsync();
        Assert.All(Defaults, name => Assert.Single(names, current => current == name));
        Assert.Contains(custom.Name, names);
        Assert.Equal(categories.Single(category => category.Name == "Books").CategoryId,
            (await db.Categories.SingleAsync(category => category.Name == "Books")).CategoryId);
    }

    [Fact]
    public async Task Create_ValidatesInputAndJwtAuthorization()
    {
        using var student = await StudentAsync();
        using var anonymous = factory.CreateClient();
        var category = await CategoryIdAsync("Books");
        var request = Request(category);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync(EquipmentRoute, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(EquipmentRoute + "/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(CategoriesRoute)).StatusCode);

        var admin = await factory.LoginAsSeededAdminAsync(anonymous);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, admin.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await adminClient.PostAsJsonAsync(EquipmentRoute, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await adminClient.GetAsync(CategoriesRoute)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await student.Client.PostAsJsonAsync(EquipmentRoute, Request(0))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.Client.PostAsJsonAsync(EquipmentRoute, Request(int.MaxValue))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await student.Client.PostAsJsonAsync(EquipmentRoute, Request(category, " "))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await student.Client.PostAsJsonAsync(EquipmentRoute,
            Request(category, description: new string('x', 2001)))).StatusCode);

        await SuspendAsync(student.Id, admin.User.UserId);
        Assert.Equal(HttpStatusCode.Unauthorized, (await student.Client.PostAsJsonAsync(EquipmentRoute, request)).StatusCode);
    }

    [Fact]
    public async Task Owner_CanCreateReadUpdateAndSoftRemove()
    {
        using var owner = await StudentAsync();
        using var viewer = await StudentAsync();
        var books = await CategoryIdAsync("Books");
        var electronics = await CategoryIdAsync("Electronics");
        var (created, path) = await CreateAsync(owner.Client, Request(books));

        Assert.Equal("Books", created.CategoryName);
        Assert.Equal(created.EquipmentId, (await owner.Client.GetFromJsonAsync<EquipmentResponse>(path))!.EquipmentId);
        Assert.Equal(created.EquipmentId, (await viewer.Client.GetFromJsonAsync<EquipmentResponse>(path))!.EquipmentId);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.GetAsync(EquipmentRoute + "/2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.DeleteAsync(EquipmentRoute + "/2147483647")).StatusCode);

        var update = new UpdateEquipmentRequest
        {
            Title = "Updated",
            Description = "Updated description",
            CategoryId = electronics,
            RowVersion = created.RowVersion
        };

        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.Client.PutAsJsonAsync(path, update)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.Client.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await owner.Client.PutAsJsonAsync(path, Request(electronics, ""))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await owner.Client.PutAsJsonAsync(path, Request(int.MaxValue))).StatusCode);

        var updated = await owner.Client.PutAsJsonAsync(path, update);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var details = (await updated.Content.ReadFromJsonAsync<EquipmentResponse>())!;
        Assert.Equal("Updated", details.Title);
        Assert.Equal("Electronics", details.CategoryName);
        Assert.Equal(owner.Id, details.OwnerId);
        Assert.Equal(created.CreatedAt, details.CreatedAt);
        Assert.NotNull(details.UpdatedAt);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.Client.PutAsJsonAsync(path, update)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.DeleteAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.Client.PutAsJsonAsync(path, update)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.Client.GetAsync(path)).StatusCode);
        Assert.DoesNotContain((await owner.Client.GetFromJsonAsync<EquipmentResponse[]>(EquipmentRoute + "/mine"))!,
            item => item.EquipmentId == created.EquipmentId);

        await using var db = factory.CreateDbContext();
        Assert.True((await db.Equipments.FindAsync(created.EquipmentId))!.IsRemoved);
    }

    [Fact]
    public async Task Browse_FiltersSortsPaginatesAndHidesInaccessibleListings()
    {
        using var owner = await StudentAsync();
        using var viewer = await StudentAsync();
        using var suspended = await StudentAsync();
        using var anonymous = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anonymous);
        var books = await CategoryIdAsync("Books");
        var electronics = await CategoryIdAsync("Electronics");
        var search = Guid.NewGuid().ToString("N");
        var (first, firstPath) = await CreateAsync(owner.Client, Request(books, "Z " + search));
        var (second, _) = await CreateAsync(owner.Client, Request(books, "A", search));
        var (loan, loanPath) = await CreateAsync(owner.Client, Request(books, "Loan " + search));
        await CreateAsync(owner.Client, Request(electronics, search));
        await CreateAsync(viewer.Client, Request(books, search));
        var (_, removedPath) = await CreateAsync(owner.Client, Request(books, search));
        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.DeleteAsync(removedPath)).StatusCode);
        var (_, suspendedPath) = await CreateAsync(suspended.Client, Request(books, search));
        await SuspendAsync(suspended.Id, admin.User.UserId);

        await using (var db = factory.CreateDbContext())
        {
            var equipment = (await db.Equipments.FindAsync(loan.EquipmentId))!;
            equipment.MarkAsOnLoan();
            var borrowing = new BorrowingRequest(loan.EquipmentId, viewer.Id, 2);
            borrowing.Approve(2);
            borrowing.MarkAsHandedOver();
            db.BorrowingRequests.Add(borrowing);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Conflict, (await owner.Client.DeleteAsync(loanPath)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await owner.Client.PutAsJsonAsync(loanPath, Request(books))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.Client.GetAsync(suspendedPath)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await viewer.Client.GetAsync(removedPath)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await viewer.Client.GetAsync(firstPath)).StatusCode);

        var url = EquipmentRoute + $"?search={search}&categoryId={books}";
        var available = url + "&availabilityStatus=Available";
        var title = (await viewer.Client.GetFromJsonAsync<EquipmentPagedResponse>(available + "&sortBy=title&pageSize=1"))!;
        Assert.Equal(second.EquipmentId, Assert.Single(title.Items).EquipmentId);
        Assert.Equal(2, title.TotalCount);
        Assert.Equal(2, title.TotalPages);
        Assert.True(title.HasNextPage);
        var oldest = (await viewer.Client.GetFromJsonAsync<EquipmentPagedResponse>(available + "&sortBy=oldest"))!;
        Assert.Equal(new[] { first.EquipmentId, second.EquipmentId }, oldest.Items.Select(item => item.EquipmentId));
        var newest = (await viewer.Client.GetFromJsonAsync<EquipmentPagedResponse>(available + "&sortBy=newest"))!;
        Assert.Equal(new[] { second.EquipmentId, first.EquipmentId }, newest.Items.Select(item => item.EquipmentId));
        var onLoan = (await viewer.Client.GetFromJsonAsync<EquipmentPagedResponse>(url + "&availabilityStatus=OnLoan"))!;
        Assert.Equal(loan.EquipmentId, Assert.Single(onLoan.Items).EquipmentId);
        var empty = (await viewer.Client.GetFromJsonAsync<EquipmentPagedResponse>(available + "&page=3&pageSize=1"))!;
        Assert.Empty(empty.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await viewer.Client.GetAsync(url + "&page=0")).StatusCode);
    }

    private static readonly string[] Defaults =
    [
        "Electronics", "Books", "Engineering Tools", "Laboratory Equipment", "Sports Equipment",
        "Calculators", "Computer Accessories", "Photography Equipment", "Drawing Tools", "Other"
    ];

    private async Task<StudentSession> StudentAsync()
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(anonymous, "Equipment Student",
            $"equipment-{Guid.NewGuid():N}@university.edu", $"96179{Random.Shared.Next(100_000, 999_999)}");
        return new StudentSession(auth.User.UserId,
            BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, auth.AccessToken));
    }

    private async Task<int> CategoryIdAsync(string name)
    {
        await using var db = factory.CreateDbContext();
        return await db.Categories.Where(category => category.Name == name)
            .Select(category => category.CategoryId).SingleAsync();
    }

    private async Task SuspendAsync(int studentId, int adminId)
    {
        await using var db = factory.CreateDbContext();
        var student = (await db.Users.FindAsync(studentId))!;
        var admin = (await db.Users.FindAsync(adminId))!;
        student.Suspend(admin, "Integration test");
        await db.SaveChangesAsync();
    }

    private static CreateEquipmentRequest Request(int categoryId, string title = "Listing", string description = "Description") =>
        new() { CategoryId = categoryId, Title = title, Description = description };

    private static async Task<(EquipmentResponse Equipment, string Path)> CreateAsync(HttpClient client, CreateEquipmentRequest request)
    {
        using var response = await client.PostAsJsonAsync(EquipmentRoute, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var equipment = (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!;
        var location = Assert.IsType<Uri>(response.Headers.Location);
        Assert.Equal(EquipmentRoute + "/" + equipment.EquipmentId, location.AbsolutePath);
        return (equipment, location.AbsolutePath);
    }

    private sealed record StudentSession(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}
