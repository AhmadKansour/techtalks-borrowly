using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Auth;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class LoginAndPasswordIntegrationTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public LoginAndPasswordIntegrationTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96171{Random.Shared.Next(100_000, 999_999)}";

    [Fact]
    public async Task B01_Login_WithValidVerifiedCredentials_ReturnsJwtAndRefreshToken()
    {
        var client = _factory.CreateClient();
        var email = $"b01-{Guid.NewGuid():N}@university.edu";

        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "B01 Student", email, UniquePhone());

        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
        Assert.Equal(email, auth.User.Email);
        Assert.Equal("Student", auth.User.Role);
        Assert.True(auth.User.IsEmailVerified);
    }

    [Fact]
    public async Task B02_B03_B12_Login_WrongPasswordAndUnknownEmail_ReturnIdenticalGenericError()
    {
        var client = _factory.CreateClient();
        var email = $"b02-{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "B02 User", email, UniquePhone(), "CorrectPass!99");

        var wrongPassResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "WrongPassword!99"
        });

        var unknownEmailResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = $"nobody-{Guid.NewGuid():N}@university.edu",
            password = "WrongPassword!99"
        });

        var err1 = await BorrowlyWebApplicationFactory.ReadErrorAsync(wrongPassResp);
        var err2 = await BorrowlyWebApplicationFactory.ReadErrorAsync(unknownEmailResp);

        Assert.Equal(401, err1.StatusCode);
        Assert.Equal(401, err2.StatusCode);
        Assert.Equal(err1.Code, err2.Code);
        Assert.Equal(err1.Message, err2.Message);
    }

    [Fact]
    public async Task B04_B05_Login_NormalizesEmailCaseAndWhitespace()
    {
        var client = _factory.CreateClient();
        var email = $"b04.{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "B04 Student", email, UniquePhone(), "CasePass!99");

        var resp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = $"  {email.ToUpperInvariant()}  ",
            password = "CasePass!99"
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task B06_Login_SuspendedAccount_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        var email = $"b06-{Guid.NewGuid():N}@university.edu";
        var student = await _factory.RegisterVerifyAndLoginAsync(client, "B06 Student", email, UniquePhone());

        var adminAuth = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, adminAuth.AccessToken);
        var suspendResp = await adminClient.PostAsJsonAsync($"/api/admin/users/{student.User.UserId}/suspend", new
        {
            reason = "Policy breach"
        });
        suspendResp.EnsureSuccessStatusCode();

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "ValidBorrow!99"
        });

        Assert.Equal(HttpStatusCode.Forbidden, loginResp.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(loginResp);
        Assert.Equal("ACCOUNT_SUSPENDED", code);
    }

    [Fact]
    public async Task B07_B08_B09_Login_LockoutTracksFailures_BlocksDuringWindow_AndUnlocksAfterExpiry()
    {
        var client = _factory.CreateClient();
        var email = $"b07-{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "B07 Lockout", email, UniquePhone(), "LockPass!99");

        // 4 failed attempts -> 401
        for (var i = 0; i < 4; i++)
        {
            var failResp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "BadPass!1" });
            Assert.Equal(HttpStatusCode.Unauthorized, failResp.StatusCode);
        }

        // 5th failed attempt -> 429 ACCOUNT_LOCKED
        var lockResp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "BadPass!1" });
        Assert.Equal(HttpStatusCode.TooManyRequests, lockResp.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(lockResp);
        Assert.Equal("ACCOUNT_LOCKED", code);

        // Correct password still blocked during lockout window
        var blockedValidResp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "LockPass!99" });
        Assert.Equal(HttpStatusCode.TooManyRequests, blockedValidResp.StatusCode);

        // Advance clock past 15-minute lockout
        _factory.DateTimeProvider.Advance(TimeSpan.FromMinutes(16));
        try
        {
            var recoveredResp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "LockPass!99" });
            Assert.Equal(HttpStatusCode.OK, recoveredResp.StatusCode);
        }
        finally
        {
            _factory.DateTimeProvider.Reset();
        }
    }

    [Fact]
    public async Task B10_B11_ChangePassword_VerifiesOldHash_UpdatesHash_AndRejectsOldPassword()
    {
        var client = _factory.CreateClient();
        var email = $"b10-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "B10 Student", email, UniquePhone(), "OldVault!99");
        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);

        var badCurrent = await authed.PutAsJsonAsync("/api/profile/password", new
        {
            currentPassword = "WrongCurrent!99",
            newPassword = "NewVault!99",
            confirmNewPassword = "NewVault!99"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, badCurrent.StatusCode);

        var okChange = await authed.PutAsJsonAsync("/api/profile/password", new
        {
            currentPassword = "OldVault!99",
            newPassword = "NewVault!99",
            confirmNewPassword = "NewVault!99"
        });
        Assert.Equal(HttpStatusCode.OK, okChange.StatusCode);

        var oldLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "OldVault!99" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "NewVault!99" });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }
}
