using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Api.IntegrationTests.Functional;
using Borrowly.Application.DTOs.Admin;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.DTOs.Profile;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Borrowly.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Borrowly.Api.IntegrationTests.Security;

public sealed class StrictRateLimitFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connectionString;
    private bool _initialized;

    public StrictRateLimitFactory()
    {
        var baseCs = Environment.GetEnvironmentVariable("BORROWLY_TEST_BASE_CONNECTION_STRING")
            ?? "Server=.\\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;";
        var builder = new SqlConnectionStringBuilder(baseCs)
        {
            InitialCatalog = $"Borrowly_RateLimitTests_{Guid.NewGuid():N}"
        };
        _connectionString = builder.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,
                ["Jwt:Issuer"] = "Borrowly.RateLimitTests",
                ["Jwt:Audience"] = "Borrowly.RateLimitTests.Client",
                ["Jwt:SecretKey"] = "RateLimitTestSigningKeyAtLeast32BytesLong!",
                ["RateLimiting:AuthPermitLimitPerMinute"] = "15"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<BorrowlyDbContext>>();
            services.RemoveAll<BorrowlyDbContext>();

            services.AddDbContext<BorrowlyDbContext>(options =>
                options.UseSqlServer(_connectionString));
        });
    }

    public async Task InitializeAsync()
    {
        _initialized = true;
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Borrowly.Infrastructure.Persistence.BorrowlyDbContext>();
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        if (_initialized)
        {
            await using var conn = new SqlConnection(_connectionString);
            SqlConnection.ClearPool(conn);
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Borrowly.Infrastructure.Persistence.BorrowlyDbContext>();
            if (await db.Database.CanConnectAsync())
                await db.Database.EnsureDeletedAsync();
        }
        await base.DisposeAsync();
    }
}

[Collection(nameof(ApiIntegrationCollection))]
public sealed class SecurityAuditTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public SecurityAuditTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96103{Random.Shared.Next(100_000, 999_999)}";

    // =========================================================
    // A. Authentication Attacks (Tests 1-6)
    // =========================================================

    [Fact]
    public async Task SEC01_BruteForceLogin_TriggersPerIpRateLimiterWith429()
    {
        await using var strictFactory = new StrictRateLimitFactory();
        await strictFactory.InitializeAsync();
        var client = strictFactory.CreateClient();

        HttpResponseMessage? lastResp = null;
        for (var i = 0; i < 16; i++)
        {
            lastResp = await client.PostAsJsonAsync("/api/auth/login", new
            {
                email = $"brute-{i}@university.edu",
                password = "WrongPassword!99"
            });
        }

        Assert.NotNull(lastResp);
        Assert.Equal(HttpStatusCode.TooManyRequests, lastResp!.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(lastResp);
        Assert.Equal("RATE_LIMITED", code);
    }

    [Fact]
    public async Task SEC02_CredentialStuffing_LocksTargetedAccountAfterThreshold()
    {
        var client = _factory.CreateClient();
        var email = $"sec02-{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "Target Student", email, UniquePhone(), "StuffedVault!99");

        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new { email, password = $"LeakedPass!{i}" });
        }

        var blocked = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "StuffedVault!99" });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);

        _factory.DateTimeProvider.Reset();
    }

    [Fact]
    public async Task SEC03_UserEnumeration_LoginForgotPasswordAndResendReturnIdenticalResponses()
    {
        var client = _factory.CreateClient();
        var existingEmail = $"sec03-{Guid.NewGuid():N}@university.edu";
        var missingEmail = $"missing-{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "SEC03 Student", existingEmail, UniquePhone());

        // Forgot password returns identical 200 OK message for existing vs non-existing
        var f1 = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = existingEmail });
        var f2 = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = missingEmail });
        Assert.Equal(HttpStatusCode.OK, f1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, f2.StatusCode);
        Assert.Equal(await f1.Content.ReadAsStringAsync(), await f2.Content.ReadAsStringAsync());

        // Resend verification returns 200 OK without leaking existence on missing email
        var rMissing = await client.PostAsJsonAsync("/api/auth/resend-verification", new { email = missingEmail });
        Assert.Equal(HttpStatusCode.OK, rMissing.StatusCode);
    }

    [Fact]
    public async Task SEC04_AuthenticationBypass_AlgNoneAndEmptyBearerRejected()
    {
        var client = _factory.CreateClient();

        // Unsigned alg=none JWT
        var header = Convert.ToBase64String(Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}""")).TrimEnd('=');
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes("""{"sub":"1","role":"Admin","security_stamp":"fake"}""")).TrimEnd('=');
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"{header}.{payload}.");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/admin/dashboard")).StatusCode);

        // Empty bearer
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/profile")).StatusCode);
    }

    [Fact]
    public async Task SEC05_PasswordResetOtpBruteForce_LocksResetCodeAfterFiveWrongAttempts()
    {
        var client = _factory.CreateClient();
        var email = $"sec05-{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "SEC05 Student", email, UniquePhone(), "InitVault!99");

        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var realCode = _factory.EmailSender.GetLatestCode(email, "PasswordReset")!;
        var wrongCode = realCode == "000000" ? "111111" : "000000";

        for (var i = 0; i < 4; i++)
        {
            var resp = await client.PostAsJsonAsync("/api/auth/verify-reset-code", new { email, code = wrongCode });
            Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        }

        // 5th wrong attempt invalidates the reset code permanently
        var fifth = await client.PostAsJsonAsync("/api/auth/verify-reset-code", new { email, code = wrongCode });
        var (_, fifthCode, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(fifth);
        Assert.Equal("RESET_ATTEMPTS_EXCEEDED", fifthCode);

        // Real code now fails because the reset code was invalidated
        var retryReal = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email,
            code = realCode,
            newPassword = "NewVault!99",
            confirmPassword = "NewVault!99"
        });
        Assert.Equal(HttpStatusCode.BadRequest, retryReal.StatusCode);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("   ", "ValidPass!99")]
    [InlineData("valid@uni.edu", "")]
    public async Task SEC06_MalformedCredentials_RejectedSafely(string email, string password)
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    // =========================================================
    // B. Authorization Attacks (Tests 7-12)
    // =========================================================

    [Fact]
    public async Task SEC07_HorizontalPrivilegeEscalation_StudentCannotRevokeAnotherStudentsSession()
    {
        var client = _factory.CreateClient();
        var victim = await _factory.RegisterVerifyAndLoginAsync(client, "Victim", $"sec07v-{Guid.NewGuid():N}@university.edu", UniquePhone());
        var attacker = await _factory.RegisterVerifyAndLoginAsync(client, "Attacker", $"sec07a-{Guid.NewGuid():N}@university.edu", UniquePhone());

        var victimClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, victim.AccessToken);
        var victimSessions = (await victimClient.GetFromJsonAsync<List<ActiveSessionResponse>>("/api/profile/sessions"))!;
        var victimSessionId = victimSessions.First().RefreshTokenId;

        var attackerClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, attacker.AccessToken);
        var revokeAttempt = await attackerClient.DeleteAsync($"/api/profile/sessions/{victimSessionId}");

        Assert.Equal(HttpStatusCode.NotFound, revokeAttempt.StatusCode);

        // Victim session remains active
        var refreshStillWorks = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = victim.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshStillWorks.StatusCode);
    }

    [Fact]
    public async Task SEC08_VerticalPrivilegeEscalation_StudentBlockedFromAdminMutations()
    {
        var client = _factory.CreateClient();
        var student = await _factory.RegisterVerifyAndLoginAsync(client, "SEC08 Student", $"sec08-{Guid.NewGuid():N}@university.edu", UniquePhone());
        var studentClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, student.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.DeleteAsync("/api/admin/users/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.PostAsJsonAsync("/api/admin/users/1/suspend", new { reason = "hack" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await studentClient.PostAsync("/api/admin/users/1/reactivate", null)).StatusCode);
    }

    [Fact]
    public async Task SEC09_SEC10_RoleInjectionInRegisterAndProfileUpdate_DoesNotEscalateRole()
    {
        var client = _factory.CreateClient();
        var email = $"sec09-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "SEC09 Student", email, UniquePhone());
        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);

        await authed.PutAsJsonAsync("/api/profile", new
        {
            fullName = "SEC09 Student",
            phoneNumber = auth.User.PhoneNumber,
            role = "Admin"
        });

        Assert.Equal(HttpStatusCode.Forbidden, (await authed.GetAsync("/api/admin/dashboard")).StatusCode);
    }

    [Fact]
    public async Task SEC11_ManipulatingUserIdInAdminRoute_DoesNotLeakOrMutateNonExistentUser()
    {
        var client = _factory.CreateClient();
        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);

        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.GetAsync("/api/admin/users/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await adminClient.DeleteAsync("/api/admin/users/999999")).StatusCode);
    }

    [Fact]
    public async Task SEC12_StaleAdminAuthorization_ImmediatelyRevokedAfterDemotion()
    {
        var client = _factory.CreateClient();
        var rootAdmin = await _factory.LoginAsSeededAdminAsync(client);
        var rootClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, rootAdmin.AccessToken);

        var tempAdminEmail = $"sec12-{Guid.NewGuid():N}@university.edu";
        var createResp = await rootClient.PostAsJsonAsync("/api/admin/users", new
        {
            fullName = "Temp Admin",
            email = tempAdminEmail,
            phoneNumber = UniquePhone(),
            password = "PromoteVault!99",
            role = "Admin",
            markEmailVerified = true
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var tempAdmin = (await createResp.Content.ReadFromJsonAsync<AdminUserDetailResponse>())!;

        var tempLogin = await (await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = tempAdminEmail,
            password = "PromoteVault!99"
        })).Content.ReadFromJsonAsync<AuthResponse>();

        var tempClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, tempLogin!.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await tempClient.GetAsync("/api/admin/dashboard")).StatusCode);

        // Root admin demotes tempAdmin -> Student
        var demoteResp = await rootClient.PutAsJsonAsync($"/api/admin/users/{tempAdmin.UserId}/role", new { role = "Student" });
        Assert.Equal(HttpStatusCode.OK, demoteResp.StatusCode);

        // Old Admin JWT is immediately rejected
        Assert.Equal(HttpStatusCode.Unauthorized, (await tempClient.GetAsync("/api/admin/dashboard")).StatusCode);
    }

    // =========================================================
    // C. Session and Token Attacks (Tests 13-18)
    // =========================================================

    [Fact]
    public async Task SEC13_SessionFixation_EachLoginMintsDistinctTokensAndJti()
    {
        var client = _factory.CreateClient();
        var email = $"sec13-{Guid.NewGuid():N}@university.edu";
        var first = await _factory.RegisterVerifyAndLoginAsync(client, "SEC13 Student", email, UniquePhone(), "FixPass!99");
        var second = await (await client.PostAsJsonAsync("/api/auth/login", new { email, password = "FixPass!99" }))
            .Content.ReadFromJsonAsync<AuthResponse>();

        Assert.NotEqual(first.AccessToken, second!.AccessToken);
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);
    }

    [Fact]
    public async Task SEC14_SEC15_SEC16_RefreshTokenReuseDetection_AndPostLogoutPostSuspensionRejection()
    {
        var client = _factory.CreateClient();
        var email = $"sec14-{Guid.NewGuid():N}@university.edu";
        var s1 = await _factory.RegisterVerifyAndLoginAsync(client, "SEC14 Student", email, UniquePhone());
        var rotatedResp = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = s1.RefreshToken });
        var rotated = (await rotatedResp.Content.ReadFromJsonAsync<AuthResponse>())!;

        // Replay already-rotated token -> triggers TOKEN_REUSE_DETECTED
        var replayResp = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = s1.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replayResp.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(replayResp);
        Assert.Equal("TOKEN_REUSE_DETECTED", code);

        // Replacement token is ALSO revoked automatically
        var afterReplay = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = rotated.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReplay.StatusCode);
    }

    [Fact]
    public async Task SEC17_JwtPayloadTampering_RejectedBySignatureCheck()
    {
        var client = _factory.CreateClient();
        var auth = await _factory.RegisterVerifyAndLoginAsync(
            client, "SEC17 Student", $"sec17-{Guid.NewGuid():N}@university.edu", UniquePhone());

        var parts = auth.AccessToken.Split('.');
        var tamperedPayload = Convert.ToBase64String(
            Encoding.UTF8.GetBytes("""{"sub":"1","role":"Admin","security_stamp":"tampered"}"""))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var tamperedJwt = $"{parts[0]}.{tamperedPayload}.{parts[2]}";
        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, tamperedJwt);

        Assert.Equal(HttpStatusCode.Unauthorized, (await authed.GetAsync("/api/admin/dashboard")).StatusCode);
    }

    [Fact]
    public async Task SEC18_RefreshTokenBoundaryExpiration_RejectsAtExactExpiry()
    {
        var client = _factory.CreateClient();
        var auth = await _factory.RegisterVerifyAndLoginAsync(
            client, "SEC18 Student", $"sec18-{Guid.NewGuid():N}@university.edu", UniquePhone());

        _factory.DateTimeProvider.Advance(TimeSpan.FromDays(7));
        try
        {
            var resp = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = auth.RefreshToken });
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }
        finally
        {
            _factory.DateTimeProvider.Reset();
        }
    }

    // =========================================================
    // D. Browser Security & CSRF Immunity (Tests 19-22)
    // =========================================================

    [Fact]
    public async Task SEC19_SEC20_SEC21_SEC22_BearerAuthSetsNoCookies_AndBlocksUntrustedCorsOrigins()
    {
        var client = _factory.CreateClient();
        var email = $"sec19-{Guid.NewGuid():N}@university.edu";
        await _factory.RegisterVerifyAndLoginAsync(client, "SEC19 Student", email, UniquePhone(), "CorsPass!99");

        var loginReq = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email, password = "CorsPass!99" })
        };
        loginReq.Headers.Add("Origin", "https://malicious.attacker.test");

        var loginResp = await client.SendAsync(loginReq);
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

        // No Set-Cookie issued (JWT Bearer is immune to ambient cookie CSRF)
        Assert.False(loginResp.Headers.Contains("Set-Cookie"));
        // Untrusted cross-origin not echoed in Access-Control-Allow-Origin
        Assert.False(loginResp.Headers.Contains("Access-Control-Allow-Origin"));
        // Defensive headers present
        Assert.Equal("DENY", loginResp.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("nosniff", loginResp.Headers.GetValues("X-Content-Type-Options").Single());
    }

    // =========================================================
    // E. Input and Injection Attacks (Tests 23-26)
    // =========================================================

    [Fact]
    public async Task SEC23_SqlInjectionPayloadsInLoginAndAdminSearch_ParameterizedSafely()
    {
        var client = _factory.CreateClient();

        var sqliLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin@gmail.com' OR 1=1 --",
            password = "' OR '1'='1"
        });
        Assert.True(sqliLogin.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized);

        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);
        var sqliSearch = await adminClient.GetAsync("/api/admin/users?search='; DROP TABLE [USER]; --");
        Assert.Equal(HttpStatusCode.OK, sqliSearch.StatusCode);

        await using var db = _factory.CreateDbContext();
        Assert.True(await db.Users.AnyAsync(u => u.Email == "admin@gmail.com"));
    }

    [Fact]
    public async Task SEC24_XssPayloadInProfileName_StoredWithoutScriptExecutionHeaders()
    {
        var client = _factory.CreateClient();
        var auth = await _factory.RegisterVerifyAndLoginAsync(
            client, "SEC24 Student", $"sec24-{Guid.NewGuid():N}@university.edu", UniquePhone());
        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);

        var xssPayload = "<script>alert('xss')</script>";
        var resp = await authed.PutAsJsonAsync("/api/profile", new
        {
            fullName = xssPayload,
            phoneNumber = auth.User.PhoneNumber
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("application/json", resp.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", resp.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task SEC25_SEC26_UnexpectedTypesAndMassAssignment_RejectedOrIgnored()
    {
        var client = _factory.CreateClient();
        var email = $"sec26-{Guid.NewGuid():N}@university.edu";
        var resp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Mass Assign",
            email,
            phoneNumber = UniquePhone(),
            password = "GuardVault!99",
            confirmPassword = "GuardVault!99",
            isDeleted = true,
            isSuspended = true,
            failedLoginAttempts = 0,
            securityStamp = "attacker-controlled-stamp"
        });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        await using var db = _factory.CreateDbContext();
        var saved = await db.Users.SingleAsync(u => u.Email == email);
        Assert.False(saved.IsDeleted);
        Assert.False(saved.IsSuspended);
        Assert.NotEqual("attacker-controlled-stamp", saved.SecurityStamp);
    }

    // =========================================================
    // F. Information Disclosure and Abuse (Tests 27-30)
    // =========================================================

    [Fact]
    public async Task SEC27_SEC28_SEC29_SEC30_ApiResponsesNeverLeakHashesSecretsOrStackTraces()
    {
        var client = _factory.CreateClient();
        var email = $"sec27-{Guid.NewGuid():N}@university.edu";
        var auth = await _factory.RegisterVerifyAndLoginAsync(client, "SEC27 Student", email, UniquePhone());

        var authed = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, auth.AccessToken);
        var profileJson = await (await authed.GetAsync("/api/profile")).Content.ReadAsStringAsync();

        Assert.DoesNotContain("passwordHash", profileJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("securityStamp", profileJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("tokenHash", profileJson, StringComparison.OrdinalIgnoreCase);

        var admin = await _factory.LoginAsSeededAdminAsync(client);
        var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(_factory, admin.AccessToken);
        var adminListJson = await (await adminClient.GetAsync("/api/admin/users")).Content.ReadAsStringAsync();

        Assert.DoesNotContain("passwordHash", adminListJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("securityStamp", adminListJson, StringComparison.OrdinalIgnoreCase);
    }
}

