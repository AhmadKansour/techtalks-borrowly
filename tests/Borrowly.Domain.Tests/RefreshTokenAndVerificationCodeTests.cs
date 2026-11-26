using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Tests;

public class RefreshTokenAndVerificationCodeTests
{
    [Fact]
    public void RefreshToken_ActiveExpiredAndRevokedStatesBehaveCorrectly()
    {
        var created = new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
        var expires = created.AddDays(7);

        var token = new RefreshToken(1, "hash-abc", expires, created, "127.0.0.1");

        Assert.True(token.IsActive(created.AddDays(1)));
        Assert.False(token.IsExpired(created.AddDays(1)));
        Assert.True(token.IsExpired(expires));
        Assert.False(token.IsActive(expires));

        token.Revoke(created.AddHours(2), "Rotated", "hash-def");

        Assert.True(token.IsRevoked);
        Assert.False(token.IsActive(created.AddHours(3)));
        Assert.Equal("Rotated", token.RevokedReason);
        Assert.Equal("hash-def", token.ReplacedByTokenHash);
    }

    [Fact]
    public void EmailVerificationCode_LocksOutAfterMaxAttempts()
    {
        var created = new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
        var expires = created.AddMinutes(10);

        var code = new EmailVerificationCode(1, "code-hash", VerificationPurpose.EmailVerification, expires, created, maxAttempts: 3);

        Assert.True(code.CanVerify(created.AddMinutes(1)));

        code.RecordFailedAttempt();
        code.RecordFailedAttempt();
        Assert.True(code.CanVerify(created.AddMinutes(2)));

        code.RecordFailedAttempt();
        Assert.True(code.HasExceededAttempts);
        Assert.True(code.IsUsed);
        Assert.False(code.CanVerify(created.AddMinutes(2)));
    }

    [Fact]
    public void EmailVerificationCode_MarkUsedSetsUsedTimestampAndPreventsReuse()
    {
        var created = new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);
        var code = new EmailVerificationCode(1, "code-hash", VerificationPurpose.EmailVerification, created.AddMinutes(10), created);

        code.MarkUsed(created.AddMinutes(2));

        Assert.True(code.IsUsed);
        Assert.Equal(created.AddMinutes(2), code.UsedAt);
        Assert.Throws<InvalidOperationException>(() => code.MarkUsed(created.AddMinutes(3)));
    }
}
