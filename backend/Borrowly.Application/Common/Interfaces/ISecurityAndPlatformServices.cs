using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Common.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default);
}

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);

    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}

public interface IJwtTokenService
{
    (string AccessToken, DateTime ExpiresAt) GenerateAccessToken(User user);

    (string RawToken, string TokenHash, DateTime ExpiresAt) GenerateRefreshToken(DateTime utcNow);

    string HashToken(string rawToken);

    string GenerateNumericVerificationCode(int digits = 6);

    string HashVerificationCode(string rawCode, int userId);
}

public interface IEmailSender
{
    Task SendEmailVerificationCodeAsync(
        string toEmail,
        string fullName,
        string verificationCode,
        int expiresInMinutes,
        CancellationToken ct = default);

    Task SendPasswordResetCodeAsync(
        string toEmail,
        string fullName,
        string resetCode,
        int expiresInMinutes,
        CancellationToken ct = default);
}

public sealed record GoogleUserInfo(
    string Subject,
    string Email,
    string FullName,
    bool EmailVerified);

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo> ValidateIdTokenAsync(string idToken, CancellationToken ct = default);
}

public interface ICurrentUserService
{
    int? UserId { get; }

    string? Email { get; }

    UserRole? Role { get; }

    string? SecurityStamp { get; }

    bool IsAuthenticated { get; }
}
