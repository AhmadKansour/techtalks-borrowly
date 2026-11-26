namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents a hashed, revocable JWT refresh token associated with a user session.
/// </summary>
public class RefreshToken
{
    public int RefreshTokenId { get; private set; }

    public int UserId { get; private set; }

    public string TokenHash { get; private set; } = null!;

    public DateTime ExpiresAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public string? CreatedByIp { get; private set; }

    public string? UserAgent { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public string? RevokedReason { get; private set; }

    public string? ReplacedByTokenHash { get; private set; }

    public User User { get; private set; } = null!;

    protected RefreshToken() { }

    public RefreshToken(
        int userId,
        string tokenHash,
        DateTime expiresAt,
        DateTime createdAt,
        string? createdByIp = null,
        string? userAgent = null)
    {
        if (userId <= 0)
            throw new ArgumentOutOfRangeException(nameof(userId), "User ID must be greater than zero.");

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("Token hash is required.", nameof(tokenHash));

        if (expiresAt <= createdAt)
            throw new ArgumentException("Expiration must be after creation time.", nameof(expiresAt));

        UserId = userId;
        TokenHash = tokenHash.Trim();
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
        CreatedByIp = string.IsNullOrWhiteSpace(createdByIp) ? null : createdByIp.Trim();
        UserAgent = string.IsNullOrWhiteSpace(userAgent)
            ? null
            : userAgent.Trim()[..Math.Min(userAgent.Trim().Length, 300)];
    }

    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAt;

    public bool IsRevoked => RevokedAt.HasValue;

    public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpired(utcNow);

    public void Revoke(DateTime utcNow, string reason, string? replacedByTokenHash = null)
    {
        if (IsRevoked)
            return;

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Revocation reason is required.", nameof(reason));

        RevokedAt = utcNow;
        RevokedReason = reason.Trim();
        ReplacedByTokenHash = string.IsNullOrWhiteSpace(replacedByTokenHash)
            ? null
            : replacedByTokenHash.Trim();
    }
}
