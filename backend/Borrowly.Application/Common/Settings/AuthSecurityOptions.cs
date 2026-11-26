namespace Borrowly.Application.Common.Settings;

public sealed class AuthSecurityOptions
{
    public const string SectionName = "AuthSecurity";

    public int MaxFailedLoginAttempts { get; set; } = 5;

    public int LockoutMinutes { get; set; } = 15;

    public int VerificationCodeExpiryMinutes { get; set; } = 10;

    public int VerificationMaxAttempts { get; set; } = 5;

    public int VerificationResendCooldownSeconds { get; set; } = 60;

    public int RefreshTokenExpiryDays { get; set; } = 7;
}
