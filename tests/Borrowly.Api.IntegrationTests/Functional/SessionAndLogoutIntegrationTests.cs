using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.DTOs.Profile;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class SessionAndLogoutIntegrationTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public SessionAndLogoutIntegrationTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96176{Random.Shared.Next(100_000, 999_999)}";

    [Fact]
    public async Task C01_C02_C03_Logout_RevokesRefreshToken_AndPreventsReuse()
    {
        var client = _factory.CreateClient();
        var email = $"c01-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "C01 User", email, UniquePhone());

        var logoutResp = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, logoutResp.StatusCode);

        var reuseResp = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResp.StatusCode);
    }

    [Fact]
    public async Task C04_Refresh_WithExpiredToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();
        var email = $"c04-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "C04 User", email, UniquePhone());

        _factory.DateTimeProvider.Advance(TimeSpan.FromDays(8));
        try
        {
            var resp = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
            var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(resp);
            Assert.Equal("REFRESH_TOKEN_EXPIRED", code);
        }
        finally
        {
            _factory.DateTimeProvider.Reset();
        }
    }

    [Fact]
    public async Task C05_C08_C09_MultipleSessions_LogoutOnePreservesOther()
    {
        var client = _factory.CreateClient();
        var email = $"c05-{Guid.NewGuid():N}@university.edu";
        var session1 = await _factory.RegisterVerifyAndLoginAsync(client, "C05 Student", email, UniquePhone(), "MultiPass!99");

        var login2Resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "MultiPass!99" });
        login2Resp.EnsureSuccessStatusCode();
        var session2 = (await login2Resp.Content.ReadFromJsonAsync<AuthResponse>())!;

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, session2.AccessToken);
        var sessionsResp = await authed.GetAsync("/api/profile/sessions");
        sessionsResp.EnsureSuccessStatusCode();
        var activeSessions = (await sessionsResp.Content.ReadFromJsonAsync<List<ActiveSessionResponse>>())!;
        Assert.True(activeSessions.Count >= 2);

        // Logout only session1
        await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = session1.RefreshToken });

        // Session1 cannot refresh, session2 CAN refresh
        var s1Refresh = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = session1.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, s1Refresh.StatusCode);

        var s2Refresh = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = session2.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, s2Refresh.StatusCode);
    }

    [Fact]
    public async Task C06_Suspension_ImmediatelyRevokesAccessAndRefreshSessions()
    {
        var client = _factory.CreateClient();
        var email = $"c06-{Guid.NewGuid():N}@university.edu";
        var student = await _factory.RegisterVerifyAndLoginAsync(client, "C06 Student", email, UniquePhone());

        var studentClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, student.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await studentClient.GetAsync("/api/profile")).StatusCode);

        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);
        var suspendResp = await adminClient.PostAsJsonAsync($"/api/admin/users/{student.User.UserId}/suspend", new
        {
            reason = "Suspended during active session"
        });
        suspendResp.EnsureSuccessStatusCode();

        // Existing JWT access token is immediately rejected
        Assert.Equal(HttpStatusCode.Unauthorized, (await studentClient.GetAsync("/api/profile")).StatusCode);

        // Refresh token is also revoked
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = student.RefreshToken })).StatusCode);
    }

    [Fact]
    public async Task C07_LogoutAll_RevokesAllRefreshTokensAndInvalidatesJwt()
    {
        var client = _factory.CreateClient();
        var email = $"c07-{Guid.NewGuid():N}@university.edu";
        var s1 = await _factory.RegisterVerifyAndLoginAsync(client, "C07 User", email, UniquePhone(), "AllOutPass!99");
        var s2Resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "AllOutPass!99" });
        var s2 = (await s2Resp.Content.ReadFromJsonAsync<AuthResponse>())!;

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, s1.AccessToken);
        var logoutAllResp = await authed.PostAsync("/api/auth/logout-all", null);
        Assert.Equal(HttpStatusCode.OK, logoutAllResp.StatusCode);

        // Verify JWT rejection and revocation of both refresh tokens
        Assert.Equal(HttpStatusCode.Unauthorized, (await authed.GetAsync("/api/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = s1.RefreshToken })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = s2.RefreshToken })).StatusCode);
    }

    [Fact]
    public async Task C10_ConcurrentLogoutAndProfileRequest_HandlesSafelyWithout500()
    {
        var client = _factory.CreateClient();
        var email = $"c10-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "C10 Concurrent", email, UniquePhone());

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);

        var t1 = authed.PostAsync("/api/auth/logout-all", null);
        var t2 = authed.GetAsync("/api/profile");
        var results = await Task.WhenAll(t1, t2);

        Assert.Equal(HttpStatusCode.OK, results[0].StatusCode);
        Assert.True(results[1].StatusCode is HttpStatusCode.OK or HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task C11_ConcurrentRefresh_OnlyOneRequestSucceeds()
    {
        using var client = _factory.CreateClient();

        var email = $"c11-{Guid.NewGuid():N}@university.edu";

        var auth = await _factory.RegisterVerifyAndLoginAsync(
            client, "C11 Concurrent", email, UniquePhone());

        // Send two refresh requests using the same token
        var t1 = client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = auth.RefreshToken });

        var t2 = client.PostAsJsonAsync(
            "/api/auth/refresh",
            new { refreshToken = auth.RefreshToken });

        var results = await Task.WhenAll(t1, t2);

        // Exactly one request must succeed
        Assert.Single(results.Where(
            r => r.StatusCode == HttpStatusCode.OK));

        // The other request must be rejected safely
        Assert.Single(results.Where(
            r => r.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Conflict));
    }
}
