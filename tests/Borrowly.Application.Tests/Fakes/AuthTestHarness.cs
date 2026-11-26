using System.Reflection;
using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Common.Settings;
using Borrowly.Application.Services;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Borrowly.Infrastructure.Options;
using Borrowly.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Borrowly.Application.Tests.Fakes;

public sealed class MutableDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow { get; set; } = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);

    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}

public sealed record SentEmailRecord(string Purpose, string Email, string FullName, string Code, int ExpiresInMinutes);

public sealed class FakeEmailSender : IEmailSender
{
    public List<SentEmailRecord> SentEmails { get; } = [];

    public bool ShouldThrowOnSend { get; set; }

    public Task SendEmailVerificationCodeAsync(
        string toEmail,
        string fullName,
        string verificationCode,
        int expiresInMinutes,
        CancellationToken ct = default)
    {
        if (ShouldThrowOnSend)
            throw new InvalidOperationException("Simulated SMTP outage.");

        SentEmails.Add(new SentEmailRecord("EmailVerification", toEmail, fullName, verificationCode, expiresInMinutes));
        return Task.CompletedTask;
    }

    public Task SendPasswordResetCodeAsync(
        string toEmail,
        string fullName,
        string resetCode,
        int expiresInMinutes,
        CancellationToken ct = default)
    {
        if (ShouldThrowOnSend)
            throw new InvalidOperationException("Simulated SMTP outage.");

        SentEmails.Add(new SentEmailRecord("PasswordReset", toEmail, fullName, resetCode, expiresInMinutes));
        return Task.CompletedTask;
    }
}

public sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    public Dictionary<string, GoogleUserInfo> ValidTokens { get; } = new(StringComparer.Ordinal);

    public Task<GoogleUserInfo> ValidateIdTokenAsync(string idToken, CancellationToken ct = default)
    {
        if (ValidTokens.TryGetValue(idToken, out var info))
            return Task.FromResult(info);

        throw new AuthenticationFailedException("Invalid Google ID token.", "INVALID_GOOGLE_TOKEN");
    }
}

public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default)
        => await action(ct);
}

public sealed class InMemoryUserRepository : IUserRepository
{
    private int _nextId = 1;
    public List<User> Users { get; } = [];

    public Task<User?> GetByIdAsync(int userId, CancellationToken ct = default) =>
        Task.FromResult(Users.FirstOrDefault(u => u.UserId == userId));

    public Task<User?> GetActiveByIdAsync(int userId, CancellationToken ct = default) =>
        Task.FromResult(Users.FirstOrDefault(u => u.UserId == userId && !u.IsDeleted));

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Email == normalizedEmail && !u.IsDeleted));

    public Task<User?> GetByExternalProviderAsync(
        AuthProvider provider,
        string externalProviderId,
        CancellationToken ct = default) =>
        Task.FromResult(Users.FirstOrDefault(
            u => u.AuthProvider == provider && u.ExternalProviderId == externalProviderId && !u.IsDeleted));

    public Task<bool> ExistsByEmailAsync(string normalizedEmail, int? excludeUserId = null, CancellationToken ct = default) =>
        Task.FromResult(Users.Any(u => u.Email == normalizedEmail && (!excludeUserId.HasValue || u.UserId != excludeUserId.Value)));

    public Task<bool> ExistsByPhoneAsync(string normalizedPhone, int? excludeUserId = null, CancellationToken ct = default) =>
        Task.FromResult(Users.Any(u => u.PhoneNumber == normalizedPhone && (!excludeUserId.HasValue || u.UserId != excludeUserId.Value)));

    public Task<int> CountActiveAdminsAsync(CancellationToken ct = default) =>
        Task.FromResult(Users.Count(u => u.Role == UserRole.Admin && !u.IsDeleted && !u.IsSuspended));

    public Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedUsersAsync(
        string? search,
        UserRole? role,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = Users.Where(u => !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FullName.ToLowerInvariant().Contains(term) ||
                u.Email.ToLowerInvariant().Contains(term) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = status.Trim().ToLowerInvariant() switch
            {
                "active" => query.Where(u => !u.IsSuspended && u.IsEmailVerified),
                "suspended" => query.Where(u => u.IsSuspended),
                "unverified" => query.Where(u => !u.IsEmailVerified),
                _ => query
            };
        }

        var list = query.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.UserId).ToList();
        var paged = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult<(IReadOnlyList<User>, int)>((paged, list.Count));
    }

    public Task<AdminUserStats> GetUserStatsAsync(CancellationToken ct = default)
    {
        var active = Users.Where(u => !u.IsDeleted).ToList();
        return Task.FromResult(new AdminUserStats(
            active.Count,
            active.Count(u => !u.IsSuspended && u.IsEmailVerified),
            active.Count(u => u.IsSuspended),
            active.Count(u => u.Role == UserRole.Admin),
            active.Count(u => u.Role == UserRole.Student),
            active.Count(u => !u.IsEmailVerified)));
    }

    public Task AddAsync(User user, CancellationToken ct = default)
    {
        if (user.UserId == 0)
        {
            typeof(User).GetProperty(nameof(User.UserId), BindingFlags.Public | BindingFlags.Instance)!
                .SetValue(user, _nextId++);
        }
        Users.Add(user);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryRefreshTokenRepository : IRefreshTokenRepository
{
    private int _nextId = 1;
    private readonly InMemoryUserRepository _userRepository;
    public List<RefreshToken> Tokens { get; } = [];

    public InMemoryRefreshTokenRepository(InMemoryUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public Task<RefreshToken?> GetByIdAsync(int refreshTokenId, CancellationToken ct = default) =>
        Task.FromResult(Tokens.FirstOrDefault(t => t.RefreshTokenId == refreshTokenId));

    public Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default)
    {
        var token = Tokens.FirstOrDefault(t => t.TokenHash == tokenHash);
        if (token is not null)
        {
            var user = _userRepository.Users.First(u => u.UserId == token.UserId);
            typeof(RefreshToken).GetProperty(nameof(RefreshToken.User))!.SetValue(token, user);
        }
        return Task.FromResult(token);
    }

    public Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(int userId, CancellationToken ct = default)
    {
        IReadOnlyList<RefreshToken> active = Tokens
            .Where(t => t.UserId == userId && !t.IsRevoked)
            .ToList();
        return Task.FromResult(active);
    }

    public Task AddAsync(RefreshToken token, CancellationToken ct = default)
    {
        if (token.RefreshTokenId == 0)
        {
            typeof(RefreshToken).GetProperty(nameof(RefreshToken.RefreshTokenId), BindingFlags.Public | BindingFlags.Instance)!
                .SetValue(token, _nextId++);
        }
        Tokens.Add(token);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryEmailVerificationCodeRepository : IEmailVerificationCodeRepository
{
    public List<EmailVerificationCode> Codes { get; } = [];

    public Task<EmailVerificationCode?> GetLatestActiveCodeAsync(
        int userId,
        VerificationPurpose purpose,
        CancellationToken ct = default) =>
        Task.FromResult(Codes
            .Where(c => c.UserId == userId && c.Purpose == purpose && !c.IsUsed)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefault());

    public Task<IReadOnlyList<EmailVerificationCode>> GetActiveCodesAsync(
        int userId,
        VerificationPurpose purpose,
        CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<EmailVerificationCode>>(Codes
            .Where(c => c.UserId == userId && c.Purpose == purpose && !c.IsUsed)
            .ToList());

    public Task<EmailVerificationCode?> GetLatestCodeCreatedAfterAsync(
        int userId,
        VerificationPurpose purpose,
        DateTime afterUtc,
        CancellationToken ct = default) =>
        Task.FromResult(Codes
            .Where(c => c.UserId == userId && c.Purpose == purpose && c.CreatedAt >= afterUtc)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefault());

    public Task AddAsync(EmailVerificationCode code, CancellationToken ct = default)
    {
        Codes.Add(code);
        return Task.CompletedTask;
    }
}

public sealed class AuthTestHarness
{
    public MutableDateTimeProvider Clock { get; } = new();
    public FakeEmailSender EmailSender { get; } = new();
    public FakeGoogleTokenValidator GoogleValidator { get; } = new();
    public InMemoryUnitOfWork UnitOfWork { get; } = new();
    public InMemoryUserRepository UserRepository { get; } = new();
    public InMemoryRefreshTokenRepository RefreshTokenRepository { get; }
    public InMemoryEmailVerificationCodeRepository CodeRepository { get; } = new();
    public PasswordHasherService PasswordHasher { get; } = new();
    public JwtTokenService JwtTokenService { get; }

    public EmailVerificationService EmailVerificationService { get; }
    public PasswordResetService PasswordResetService { get; }
    public AuthService AuthService { get; }
    public ProfileService ProfileService { get; }
    public AdminUserService AdminUserService { get; }

    public AuthTestHarness()
    {
        RefreshTokenRepository = new InMemoryRefreshTokenRepository(UserRepository);

        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "Borrowly.Tests",
            Audience = "Borrowly.Tests.Client",
            SecretKey = "SuperSecretTestSigningKeyAtLeast32BytesLong!",
            AccessTokenExpirationMinutes = 15,
            VerificationCodePepper = "TestPepper123!"
        });

        var securityOptions = Options.Create(new AuthSecurityOptions
        {
            MaxFailedLoginAttempts = 5,
            LockoutMinutes = 15,
            VerificationCodeExpiryMinutes = 10,
            VerificationMaxAttempts = 5,
            VerificationResendCooldownSeconds = 60,
            RefreshTokenExpiryDays = 7
        });

        JwtTokenService = new JwtTokenService(jwtOptions, securityOptions, Clock);

        EmailVerificationService = new EmailVerificationService(
            UserRepository,
            CodeRepository,
            JwtTokenService,
            EmailSender,
            UnitOfWork,
            Clock,
            securityOptions,
            NullLogger<EmailVerificationService>.Instance);

        PasswordResetService = new PasswordResetService(
            UserRepository,
            CodeRepository,
            RefreshTokenRepository,
            JwtTokenService,
            PasswordHasher,
            EmailSender,
            UnitOfWork,
            Clock,
            securityOptions,
            NullLogger<PasswordResetService>.Instance);

        AuthService = new AuthService(
            UserRepository,
            RefreshTokenRepository,
            EmailVerificationService,
            PasswordHasher,
            JwtTokenService,
            GoogleValidator,
            UnitOfWork,
            Clock,
            securityOptions,
            NullLogger<AuthService>.Instance);

        ProfileService = new ProfileService(
            UserRepository,
            RefreshTokenRepository,
            PasswordHasher,
            JwtTokenService,
            UnitOfWork,
            Clock,
            NullLogger<ProfileService>.Instance);

        AdminUserService = new AdminUserService(
            UserRepository,
            RefreshTokenRepository,
            EmailVerificationService,
            PasswordHasher,
            UnitOfWork,
            Clock,
            NullLogger<AdminUserService>.Instance);
    }

    public async Task<User> SeedVerifiedUserAsync(
        string fullName,
        string email,
        string phone,
        string password,
        UserRole role)
    {
        var user = new User(fullName, email, "TEMP", phone, role);
        user.ChangePassword(PasswordHasher.HashPassword(user, password), Clock.UtcNow);
        user.MarkEmailVerified(Clock.UtcNow);
        await UserRepository.AddAsync(user);
        return user;
    }
}
