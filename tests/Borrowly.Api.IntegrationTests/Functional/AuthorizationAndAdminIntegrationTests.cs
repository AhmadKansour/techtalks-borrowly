using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.Common.Models;
using Borrowly.Application.DTOs.Admin;
using Borrowly.Application.DTOs.Auth;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class AuthorizationAndAdminIntegrationTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public AuthorizationAndAdminIntegrationTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96179{Random.Shared.Next(100_000, 999_999)}";

    [Fact]
    public async Task E01_E02_E04_AnonymousAndStudentAccess_EnforcesAdminBoundaries()
    {
        var anon = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/admin/users")).StatusCode);

        var studentAuth = await _factory.RegisterVerifyAndLoginAsync(
            anon, "E01 Student", $"e01-{Guid.NewGuid():N}@university.edu", UniquePhone());

        var studentClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, studentAuth.AccessToken);

        // Student can access profile
        Assert.Equal(HttpStatusCode.OK, (await studentClient.GetAsync("/api/profile")).StatusCode);

        // Student is forbidden from ALL Admin endpoints
        foreach (var route in new[] { "/api/admin/chats", "/api/admin/chats/1", "/api/admin/disputes" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync(route)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync(route)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.GetAsync("/api/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.PostAsJsonAsync("/api/admin/users", new
        {
            fullName = "Illegal",
            email = "illegal@university.edu",
            phoneNumber = UniquePhone(),
            password = "ValidUser!99",
            role = "Admin"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.PutAsJsonAsync($"/api/admin/users/{studentAuth.User.UserId}/role", new
        {
            role = "Admin"
        })).StatusCode);
    }

    [Fact]
    public async Task E03_E05_E06_E10_E11_AdminCreatesAndPromotesUser_AndRoleTakesEffectAfterRefresh()
    {
        var client = _factory.CreateClient();
        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);

        // Admin dashboard accessible
        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/api/admin/dashboard")).StatusCode);

        // Admin creates a Student
        var targetEmail = $"e05-{Guid.NewGuid():N}@university.edu";
        var createResp = await adminClient.PostAsJsonAsync("/api/admin/users", new
        {
            fullName = "Promotable Student",
            email = targetEmail,
            phoneNumber = UniquePhone(),
            password = "CampusVault!99",
            role = "Student",
            markEmailVerified = true
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = (await createResp.Content.ReadFromJsonAsync<AdminUserDetailResponse>())!;

        // Student logs in before promotion
        var studentLogin = await (await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = targetEmail,
            password = "CampusVault!99"
        })).Content.ReadFromJsonAsync<AuthResponse>();

        // Admin promotes Student -> Admin (rotates SecurityStamp!)
        var promoteResp = await adminClient.PutAsJsonAsync($"/api/admin/users/{created.UserId}/role", new { role = "Admin" });
        Assert.Equal(HttpStatusCode.OK, promoteResp.StatusCode);

        // Old Student JWT is invalidated by SecurityStamp rotation
        var oldClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, studentLogin!.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldClient.GetAsync("/api/profile")).StatusCode);

        // Re-login issues Admin JWT and grants Admin access
        var newLoginResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = targetEmail,
            password = "CampusVault!99"
        });
        var newAuth = (await newLoginResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal("Admin", newAuth.User.Role);

        var promotedClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, newAuth.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await promotedClient.GetAsync("/api/admin/dashboard")).StatusCode);
    }

    [Fact]
    public async Task E12_F01_F02_AdminListPaginationAndFiltering_AndMalformedRoleRejected()
    {
        var client = _factory.CreateClient();
        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);

        var pagedResp = await adminClient.GetAsync("/api/admin/users?role=Admin&page=1&pageSize=5");
        Assert.Equal(HttpStatusCode.OK, pagedResp.StatusCode);
        var paged = (await pagedResp.Content.ReadFromJsonAsync<PagedResult<AdminUserListItemResponse>>())!;
        Assert.NotEmpty(paged.Items);
        Assert.All(paged.Items, u => Assert.Equal("Admin", u.Role));

        var badRoleResp = await adminClient.PutAsJsonAsync($"/api/admin/users/{admin.User.UserId}/role", new
        {
            role = "SuperGodMode"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badRoleResp.StatusCode);
    }

    [Fact]
    public async Task F04_F05_F06_F07_F08_F09_F10_AdminSuspendReactivateAndGuards()
    {
        var client = _factory.CreateClient();
        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);

        var targetEmail = $"f04-{Guid.NewGuid():N}@university.edu";
        var createResp = await adminClient.PostAsJsonAsync("/api/admin/users", new
        {
            fullName = "F04 Target",
            email = targetEmail,
            phoneNumber = UniquePhone(),
            password = "SuspendVault!99",
            role = "Student",
            markEmailVerified = true
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var target = (await createResp.Content.ReadFromJsonAsync<AdminUserDetailResponse>())!;

        // Suspend user -> succeeds and records audit fields
        var suspendResp = await adminClient.PostAsJsonAsync($"/api/admin/users/{target.UserId}/suspend", new
        {
            reason = "Late equipment return"
        });
        Assert.Equal(HttpStatusCode.OK, suspendResp.StatusCode);
        var suspended = (await suspendResp.Content.ReadFromJsonAsync<AdminUserDetailResponse>())!;
        Assert.True(suspended.IsSuspended);
        Assert.Equal("Late equipment return", suspended.SuspensionReason);
        Assert.Equal(admin.User.UserId, suspended.SuspendedByUserId);
        Assert.NotNull(suspended.SuspendedAt);

        // Suspending already suspended user -> 400
        var doubleSuspend = await adminClient.PostAsJsonAsync($"/api/admin/users/{target.UserId}/suspend", new
        {
            reason = "Again"
        });
        Assert.Equal(HttpStatusCode.BadRequest, doubleSuspend.StatusCode);

        // Reactivate user -> succeeds
        var reactivateResp = await adminClient.PostAsync($"/api/admin/users/{target.UserId}/reactivate", null);
        Assert.Equal(HttpStatusCode.OK, reactivateResp.StatusCode);

        // Reactivating active user -> 400
        var doubleReactivate = await adminClient.PostAsync($"/api/admin/users/{target.UserId}/reactivate", null);
        Assert.Equal(HttpStatusCode.BadRequest, doubleReactivate.StatusCode);

        // Self-suspension prevented
        var selfSuspend = await adminClient.PostAsJsonAsync($"/api/admin/users/{admin.User.UserId}/suspend", new
        {
            reason = "Self test"
        });
        Assert.Equal(HttpStatusCode.BadRequest, selfSuspend.StatusCode);

        // Suspending another Admin prevented by domain policy
        var secondAdminResp = await adminClient.PostAsJsonAsync("/api/admin/users", new
        {
            fullName = "Second Admin",
            email = $"adm2-{Guid.NewGuid():N}@university.edu",
            phoneNumber = UniquePhone(),
            password = "BackupVault!99",
            role = "Admin",
            markEmailVerified = true
        });
        Assert.Equal(HttpStatusCode.Created, secondAdminResp.StatusCode);
        var secondAdmin = (await secondAdminResp.Content.ReadFromJsonAsync<AdminUserDetailResponse>())!;
        var suspendAdmin = await adminClient.PostAsJsonAsync($"/api/admin/users/{secondAdmin.UserId}/suspend", new
        {
            reason = "Attempt suspend admin"
        });
        Assert.Equal(HttpStatusCode.BadRequest, suspendAdmin.StatusCode);
    }
}
