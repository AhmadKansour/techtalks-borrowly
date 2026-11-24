using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents a time-limited hashed verification code sent to a user's email.
/// </summary>
public class EmailVerificationCode
{
    public int VerificationCodeId { get; private set; }

    public int UserId { get; private set; }

    public string CodeHash { get; private set; } = null!;

    public VerificationPurpose Purpose { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public int AttemptCount { get; private set; }

    public int MaxAttempts { get; private set; }

    public bool IsUsed { get; private set; }

    public DateTime? UsedAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public User User { get; private set; } = null!;

    protected EmailVerificationCode() { }

    public EmailVerificationCode(
        int userId,
        string codeHash,
        VerificationPurpose purpose,
        DateTime expiresAt,
        DateTime createdAt,
        int maxAttempts = 5)
    {
        if (userId <= 0)
            throw new ArgumentOutOfRangeException(nameof(userId), "User ID must be greater than zero.");

        if (string.IsNullOrWhiteSpace(codeHash))
            throw new ArgumentException("Code hash is required.", nameof(codeHash));

        if (!Enum.IsDefined(purpose))
            throw new ArgumentOutOfRangeException(nameof(purpose));

        if (expiresAt <= createdAt)
            throw new ArgumentException("Expiration must be after creation time.", nameof(expiresAt));

        if (maxAttempts <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxAttempts), "Max attempts must be greater than zero.");

        UserId = userId;
        CodeHash = codeHash.Trim();
        Purpose = purpose;
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
        MaxAttempts = maxAttempts;
        AttemptCount = 0;
        IsUsed = false;
    }

    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAt;

    public bool HasExceededAttempts => AttemptCount >= MaxAttempts;

    public bool CanVerify(DateTime utcNow) => !IsUsed && !IsExpired(utcNow) && !HasExceededAttempts;

    public void RecordFailedAttempt()
    {
        AttemptCount++;
        if (HasExceededAttempts)
        {
            IsUsed = true;
        }
    }

    public void MarkUsed(DateTime utcNow)
    {
        if (IsUsed)
            throw new InvalidOperationException("Verification code has already been used.");

        IsUsed = true;
        UsedAt = utcNow;
    }

    public void Invalidate(DateTime utcNow)
    {
        if (IsUsed)
            return;

        IsUsed = true;
        UsedAt = utcNow;
    }
}
