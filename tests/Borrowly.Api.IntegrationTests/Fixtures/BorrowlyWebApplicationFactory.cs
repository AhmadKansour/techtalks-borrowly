using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Borrowly.Api.IntegrationTests.Fixtures;

public sealed record CapturedEmail(string Purpose, string ToEmail, string FullName, string Code, int ExpiresInMinutes);

public sealed class CapturingEmailSender : IEmailSender
{
    private readonly object _lock = new();
    public List<CapturedEmail> SentEmails { get; } = [];
    public bool ThrowOnSend { get; set; }

    public Task SendEmailVerificationCodeAsync(
        string toEmail,
        string fullName,
        string verificationCode,
        int expiresInMinutes,
        CancellationToken ct = default)
    {
        if (ThrowOnSend)
            throw new InvalidOperationException("Simulated SMTP connection failure.");

        lock (_lock)
        {
            SentEmails.Add(new CapturedEmail("EmailVerification", toEmail, fullName, verificationCode, expiresInMinutes));
        }
        return Task.CompletedTask;
    }

    public Task SendPasswordResetCodeAsync(
        string toEmail,
        string fullName,
        string resetCode,
        int expiresInMinutes,
        CancellationToken ct = default)
    {
        if (ThrowOnSend)
            throw new InvalidOperationException("Simulated SMTP connection failure.");

        lock (_lock)
        {
            SentEmails.Add(new CapturedEmail("PasswordReset", toEmail, fullName, resetCode, expiresInMinutes));
        }
        return Task.CompletedTask;
    }

    public string? GetLatestCode(string email, string purpose)
    {
        lock (_lock)
        {
            return SentEmails
                .LastOrDefault(e =>
                    string.Equals(e.ToEmail, email, StringComparison.OrdinalIgnoreCase) &&
                    e.Purpose == purpose)
                ?.Code;
        }
    }
}

public sealed class StubGoogleTokenValidator : IGoogleTokenValidator
{
    public Dictionary<string, GoogleUserInfo> ValidTokens { get; } = new(StringComparer.Ordinal);

    public Task<GoogleUserInfo> ValidateIdTokenAsync(string idToken, CancellationToken ct = default)
    {
        if (ValidTokens.TryGetValue(idToken, out var info))
            return Task.FromResult(info);

        throw new Borrowly.Application.Common.Exceptions.AuthenticationFailedException(
            "Invalid or expired Google sign-in token.",
            "INVALID_GOOGLE_TOKEN");
    }
}

public sealed class ControllableDateTimeProvider : TimeProvider, IDateTimeProvider
{
    private DateTime _utcNow = DateTime.UtcNow;

    public DateTime UtcNow => _utcNow;

    public override DateTimeOffset GetUtcNow() => new(_utcNow, TimeSpan.Zero);

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);

    public void Reset() => _utcNow = DateTime.UtcNow;
}

public sealed class BorrowlyWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestDatabasePrefix = "Borrowly_ApiTests_";
    private readonly string _connectionString;
    private readonly string _databaseName;
    private bool _initialized;

    public CapturingEmailSender EmailSender { get; } = new();
    public StubGoogleTokenValidator GoogleTokenValidator { get; } = new();
    public ControllableDateTimeProvider DateTimeProvider { get; } = new();

    public BorrowlyWebApplicationFactory()
    {
        var baseConnectionString = Environment.GetEnvironmentVariable("BORROWLY_TEST_BASE_CONNECTION_STRING")
            ?? "Server=.\\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;";

        var builder = new SqlConnectionStringBuilder(baseConnectionString);
        if (!string.Equals(builder.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("BORROWLY_TEST_BASE_CONNECTION_STRING must target master.");
        }

        _databaseName = $"{TestDatabasePrefix}{Guid.NewGuid():N}";
        builder.InitialCatalog = _databaseName;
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
                ["Jwt:Issuer"] = "Borrowly.IntegrationTests",
                ["Jwt:Audience"] = "Borrowly.IntegrationTests.Client",
                ["Jwt:SecretKey"] = "IntegrationTestSigningKeyAtLeast32BytesLong!",
                ["Jwt:AccessTokenExpirationMinutes"] = "15",
                ["Jwt:VerificationCodePepper"] = "IntegrationTestPepper99!",
                ["GoogleAuth:ClientId"] = "test-google-client-id.apps.googleusercontent.com",
                ["AuthSecurity:MaxFailedLoginAttempts"] = "5",
                ["AuthSecurity:LockoutMinutes"] = "15",
                ["AuthSecurity:VerificationCodeExpiryMinutes"] = "10",
                ["AuthSecurity:VerificationMaxAttempts"] = "5",
                ["AuthSecurity:VerificationResendCooldownSeconds"] = "60",
                ["AuthSecurity:RefreshTokenExpiryDays"] = "7",
                ["RateLimiting:AuthPermitLimitPerMinute"] = "5000",
                ["Cors:AllowedOrigins"] = "http://localhost:5173"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<BorrowlyDbContext>>();
            services.RemoveAll<BorrowlyDbContext>();
            services.AddDbContext<BorrowlyDbContext>(options =>
                options.UseSqlServer(_connectionString));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(EmailSender);

            services.RemoveAll<IGoogleTokenValidator>();
            services.AddSingleton<IGoogleTokenValidator>(GoogleTokenValidator);

            services.RemoveAll<IDateTimeProvider>();
            services.AddSingleton<IDateTimeProvider>(DateTimeProvider);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(DateTimeProvider);
        });
    }

    public async Task InitializeAsync()
    {
        _initialized = true;
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BorrowlyDbContext>();
        await db.Database.MigrateAsync();
        await DatabaseSeeder.SeedTestUsersAsync(Services);
    }

    public new async Task DisposeAsync()
    {
        if (_initialized)
        {
            await using var conn = new SqlConnection(_connectionString);
            SqlConnection.ClearPool(conn);
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BorrowlyDbContext>();
            if (await db.Database.CanConnectAsync())
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
        await base.DisposeAsync();
    }

    public BorrowlyDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BorrowlyDbContext>()
            .UseSqlServer(_connectionString)
            .Options;
        return new BorrowlyDbContext(options);
    }

    public async Task<AuthResponse> RegisterVerifyAndLoginAsync(
        HttpClient client,
        string fullName,
        string email,
        string phone,
        string password = "ValidBorrow!99")
    {
        var regResp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName,
            email,
            phoneNumber = phone,
            password,
            confirmPassword = password
        });
        regResp.EnsureSuccessStatusCode();

        var code = EmailSender.GetLatestCode(email.Trim().ToLowerInvariant(), "EmailVerification")
            ?? throw new InvalidOperationException($"No verification code captured for {email}.");

        var verifyResp = await client.PostAsJsonAsync("/api/auth/verify-email", new
        {
            email,
            code
        });
        verifyResp.EnsureSuccessStatusCode();

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password
        });
        loginResp.EnsureSuccessStatusCode();

        return (await loginResp.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    public async Task<AuthResponse> LoginAsSeededAdminAsync(HttpClient client)
    {
        var resp = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = "admin@gmail.com",
            password = "Admin@12345"
        });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    public static HttpClient CreateAuthorizedClient(BorrowlyWebApplicationFactory factory, string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public static async Task<(int StatusCode, string Code, string Message)> ReadErrorAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(raw);
        var root = doc.RootElement;
        return (
            (int)response.StatusCode,
            root.TryGetProperty("code", out var c) ? c.GetString() ?? "" : "",
            root.TryGetProperty("message", out var m) ? m.GetString() ?? "" : ""
        );
    }
}
