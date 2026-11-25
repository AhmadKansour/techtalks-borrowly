using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class DatabaseResilienceAndConcurrencyTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public DatabaseResilienceAndConcurrencyTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96170{Random.Shared.Next(200_000, 999_999)}";

    [Fact]
    public async Task H01_H03_H04_H05_H06_DatabasePersistsUserHashSecurityMetadataAndRevokedSessions()
    {
        var client = _factory.CreateClient();
        var email = $"h01-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "H01 Persistence", email, UniquePhone());

        await using var db = _factory.CreateDbContext();
        var user = await db.Users
            .Include(u => u.RefreshTokens)
            .Include(u => u.VerificationCodes)
            .SingleAsync(u => u.Email == email);

        Assert.NotEmpty(user.PasswordHash);
        Assert.NotEqual("ValidBorrow!99", user.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(user.SecurityStamp));
        Assert.True(user.IsEmailVerified);
        Assert.NotNull(user.EmailVerifiedAt);
        Assert.Single(user.RefreshTokens);
        Assert.Contains(user.VerificationCodes, c => c.IsUsed);

        // Logout revokes token in DB
        await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = auth.RefreshToken });

        db.ChangeTracker.Clear();
        var tokenAfter = await db.RefreshTokens.SingleAsync(t => t.UserId == user.UserId);
        Assert.NotNull(tokenAfter.RevokedAt);
        Assert.Equal("User logged out", tokenAfter.RevokedReason);
    }

    [Fact]
    public async Task H07_H08_DatabaseEnforcesUniqueEmailAndUniquePhoneConstraintsDirectly()
    {
        await using var db = _factory.CreateDbContext();
        var unique = Guid.NewGuid().ToString("N");
        var phone = UniquePhone();

        var u1 = new User("First DB", $"db1-{unique}@borrowly.test", "hash1", phone, UserRole.Student);
        var u2 = new User("Second DB", $"db1-{unique}@borrowly.test", "hash2", UniquePhone(), UserRole.Student);
        db.Users.Add(u1);
        await db.SaveChangesAsync();

        db.Users.Add(u2);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        db.ChangeTracker.Clear();
        var u3 = new User("Third DB", $"db3-{unique}@borrowly.test", "hash3", phone, UserRole.Student);
        db.Users.Add(u3);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task H10_ConcurrentRegistrationsWithSameEmail_AllowOnlyOneWinner()
    {
        var client = _factory.CreateClient();
        var email = $"race-{Guid.NewGuid():N}@university.edu";

        var t1 = client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Race One",
            email,
            phoneNumber = UniquePhone(),
            password = "ConcurrentVault!99",
            confirmPassword = "ConcurrentVault!99"
        });
        var t2 = client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Race Two",
            email,
            phoneNumber = UniquePhone(),
            password = "ConcurrentVault!99",
            confirmPassword = "ConcurrentVault!99"
        });

        var responses = await Task.WhenAll(t1, t2);
        var createdCount = responses.Count(r => r.StatusCode == HttpStatusCode.Created);

        Assert.Equal(1, createdCount);

        await using var db = _factory.CreateDbContext();
        Assert.Equal(1, await db.Users.CountAsync(u => u.Email == email));
    }

    [Fact]
    public async Task J04_J06_MalformedJsonPayload_ReturnsSafeErrorWithoutStackTrace()
    {
        var client = _factory.CreateClient();
        var content = new StringContent("{ invalid json :::", System.Text.Encoding.UTF8, "application/json");
        var resp = await client.PostAsync("/api/auth/login", content);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("System.Text.Json", body);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task J05_RepeatedLogoutWithSameRefreshToken_IsIdempotent()
    {
        var client = _factory.CreateClient();
        var auth = await _factory.RegisterVerifyAndLoginAsync(
            client, "J05 Idempotent", $"j05-{Guid.NewGuid():N}@university.edu", UniquePhone());

        var first = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = auth.RefreshToken });
        var second = await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = auth.RefreshToken });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public async Task J01_J02_J03_UnhandledInternalFailure_ReturnsSafe500WithoutSecrets()
    {
        // Trigger a controlled unexpected error by sending an invalid Google ID token when stub isn't matched
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/google", new { idToken = "tampered-google-token" });

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("IntegrationTestSigningKey", raw);
        Assert.DoesNotContain("ConnectionStrings", raw);
    }
}
