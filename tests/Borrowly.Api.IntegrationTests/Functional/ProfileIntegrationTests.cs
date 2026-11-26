using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Profile;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class ProfileIntegrationTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public ProfileIntegrationTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96178{Random.Shared.Next(100_000, 999_999)}";

    [Fact]
    public async Task D01_GetProfile_ReturnsAuthenticatedUsersProfile()
    {
        var client = _factory.CreateClient();
        var email = $"d01-{Guid.NewGuid():N}@university.edu";
        var phone = UniquePhone();
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "D01 Student", email, phone);

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);
        var resp = await authed.GetAsync("/api/profile");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var profile = await resp.Content.ReadFromJsonAsync<UserProfileResponse>();
        Assert.NotNull(profile);
        Assert.Equal(email, profile.Email);
        Assert.Equal("D01 Student", profile.FullName);
        Assert.Equal(phone, profile.PhoneNumber);
    }

    [Fact]
    public async Task D02_D03_D10_UpdateProfile_UpdatesFullNameAndPhone_AndPersists()
    {
        var client = _factory.CreateClient();
        var email = $"d02-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "D02 Original", email, UniquePhone());

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);
        var newPhone = UniquePhone();
        var updateResp = await authed.PutAsJsonAsync("/api/profile", new
        {
            fullName = "D02 Updated Name",
            phoneNumber = $"+{newPhone}"
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        var refetch = await authed.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal("D02 Updated Name", refetch!.FullName);
        Assert.Equal(newPhone, refetch.PhoneNumber);
    }

    [Fact]
    public async Task D04_D08_D09_UpdateProfile_IgnoresProtectedFieldsAndRoleTampering()
    {
        var client = _factory.CreateClient();
        var email = $"d04-{Guid.NewGuid():N}@university.edu";
        var phone = UniquePhone();
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "D04 Student", email, phone);

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);
        var updateResp = await authed.PutAsJsonAsync("/api/profile", new
        {
            fullName = "D04 Renamed",
            phoneNumber = phone,
            email = "hijacked@university.edu",
            role = "Admin",
            isEmailVerified = false,
            userId = 9999
        });

        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

        await using var db = _factory.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.UserId == auth.User.UserId);
        Assert.Equal(email, user.Email);
        Assert.Equal("Student", user.Role.ToString());
        Assert.True(user.IsEmailVerified);
    }

    [Theory]
    [InlineData("", "96170123456")]
    [InlineData("Valid Name", "123")]
    [InlineData("Valid Name", "not-a-phone")]
    public async Task D05_UpdateProfile_InvalidData_ReturnsBadRequest(string fullName, string phone)
    {
        var client = _factory.CreateClient();
        var email = $"d05-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "D05 User", email, UniquePhone());

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);
        var resp = await authed.PutAsJsonAsync("/api/profile", new { fullName, phoneNumber = phone });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task D06_UpdateProfile_DuplicatePhoneNumber_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var existingPhone = UniquePhone();
        await _factory.RegisterVerifyAndLoginAsync(client, "Phone Owner", $"d06a-{Guid.NewGuid():N}@university.edu", existingPhone);

        var second = await _factory.RegisterVerifyAndLoginAsync(client, "Second User", $"d06b-{Guid.NewGuid():N}@university.edu", UniquePhone());
        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, second.AccessToken);

        var resp = await authed.PutAsJsonAsync("/api/profile", new
        {
            fullName = "Second User",
            phoneNumber = existingPhone
        });

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(resp);
        Assert.Equal("PHONE_ALREADY_EXISTS", code);
    }

    [Fact]
    public async Task D07_ProfileEndpoints_OnlyAffectAuthenticatedUserNotOtherUsers()
    {
        var client = _factory.CreateClient();
        var userA = await _factory.RegisterVerifyAndLoginAsync(client, "User A", $"d07a-{Guid.NewGuid():N}@university.edu", UniquePhone());
        var userB = await _factory.RegisterVerifyAndLoginAsync(client, "User B", $"d07b-{Guid.NewGuid():N}@university.edu", UniquePhone());

        var clientA = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, userA.AccessToken);
        await clientA.PutAsJsonAsync("/api/profile", new
        {
            userId = userB.User.UserId,
            fullName = "Modified A Only",
            phoneNumber = userA.User.PhoneNumber
        });

        var clientB = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, userB.AccessToken);
        var profileB = await clientB.GetFromJsonAsync<UserProfileResponse>("/api/profile");
        Assert.Equal("User B", profileB!.FullName);
    }
}
