using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.Tests.Fakes;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Tests;

public class AuthenticationFlowTests
{
    [Fact]
    public async Task Register_VerifyEmail_Login_Refresh_And_Logout_EndToEnd_Succeeds()
    {
        var h = new AuthTestHarness();

        // 1. Public registration creates Student and sends 6-digit code
        var reg = await h.AuthService.RegisterAsync(new RegisterRequest(
            "Alice Student",
            "Alice@University.edu",
            "96170123456",
            "StrongPass123",
            "StrongPass123"));

        Assert.True(reg.RequiresEmailVerification);
        var user = await h.UserRepository.GetByIdAsync(reg.UserId);
        Assert.NotNull(user);
        Assert.Equal(UserRole.Student, user.Role);
        Assert.False(user.IsEmailVerified);

        var sent = Assert.Single(h.EmailSender.SentEmails);
        Assert.Equal("alice@university.edu", sent.Email);
        Assert.Equal(6, sent.Code.Length);

        // 2. Login before verification is blocked
        var unverifiedEx = await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("alice@university.edu", "StrongPass123"), "127.0.0.1"));
        Assert.Equal("EMAIL_NOT_VERIFIED", unverifiedEx.Code);

        // 3. Verify email with the 6-digit code
        await h.EmailVerificationService.VerifyEmailAsync(
            new VerifyEmailRequest("alice@university.edu", sent.Code));

        Assert.True(user.IsEmailVerified);

        // 4. Login succeeds and issues JWT + refresh token
        var auth = await h.AuthService.LoginAsync(
            new LoginRequest("alice@university.edu", "StrongPass123"),
            "127.0.0.1");

        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
        Assert.Equal("Student", auth.User.Role);

        // 5. Refresh rotates refresh token
        h.Clock.Advance(TimeSpan.FromMinutes(10));
        var refreshed = await h.AuthService.RefreshTokenAsync(auth.RefreshToken, "127.0.0.1");

        Assert.NotEqual(auth.RefreshToken, refreshed.RefreshToken);

        // 6. Logout revokes active refresh token
        await h.AuthService.LogoutAsync(auth.User.UserId, refreshed.RefreshToken);
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(refreshed.RefreshToken, "127.0.0.1"));
    }

    [Fact]
    public async Task RefreshTokenReuse_RevokesAllUserSessions_AndRotatesSecurityStamp()
    {
        var h = new AuthTestHarness();
        var user = await h.SeedVerifiedUserAsync("Bob", "bob@test.edu", "96171222333", "StrongPass123", UserRole.Student);
        var stampBefore = user.SecurityStamp;

        var login = await h.AuthService.LoginAsync(new LoginRequest("bob@test.edu", "StrongPass123"), "127.0.0.1");
        var rotated = await h.AuthService.RefreshTokenAsync(login.RefreshToken, "127.0.0.1");

        // Attacker replays old rotated refresh token
        var reuseEx = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(login.RefreshToken, "10.0.0.99"));
        Assert.Equal("TOKEN_REUSE_DETECTED", reuseEx.Code);

        // Legitimate new refresh token is now also revoked, and security stamp rotated
        Assert.NotEqual(stampBefore, user.SecurityStamp);
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(rotated.RefreshToken, "127.0.0.1"));
    }

    [Fact]
    public async Task Login_LocksAccountAfterMaxFailedAttempts()
    {
        var h = new AuthTestHarness();
        await h.SeedVerifiedUserAsync("Cara", "cara@test.edu", "96176444555", "StrongPass123", UserRole.Student);

        for (var i = 0; i < 4; i++)
        {
            await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
                h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "WrongPass1"), "127.0.0.1"));
        }

        // 5th failed attempt locks out account
        var lockoutEx = await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "WrongPass1"), "127.0.0.1"));
        Assert.Equal("ACCOUNT_LOCKED", lockoutEx.Code);

        // Even correct password is rejected during lockout window
        await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "StrongPass123"), "127.0.0.1"));

        // After 15+ minutes, correct password succeeds
        h.Clock.Advance(TimeSpan.FromMinutes(16));
        var success = await h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "StrongPass123"), "127.0.0.1");
        Assert.NotNull(success.AccessToken);
    }

    [Fact]
    public async Task VerifyEmail_EnforcesExpiration_AndResendCooldown()
    {
        var h = new AuthTestHarness();
        await h.AuthService.RegisterAsync(new RegisterRequest(
            "Dan", "dan@test.edu", "96178111222", "StrongPass123", "StrongPass123"));

        var firstCode = h.EmailSender.SentEmails.Single().Code;

        // Resend immediately hits cooldown
        var cooldownEx = await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            h.EmailVerificationService.ResendVerificationCodeAsync(new ResendVerificationRequest("dan@test.edu")));
        Assert.Equal("RESEND_COOLDOWN", cooldownEx.Code);

        // Expire code after 11 minutes
        h.Clock.Advance(TimeSpan.FromMinutes(11));
        var expiredEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.EmailVerificationService.VerifyEmailAsync(new VerifyEmailRequest("dan@test.edu", firstCode)));
        Assert.Equal("VERIFICATION_CODE_EXPIRED", expiredEx.Code);

        // Resend succeeds after cooldown and works with new code
        await h.EmailVerificationService.ResendVerificationCodeAsync(new ResendVerificationRequest("dan@test.edu"));
        var secondCode = h.EmailSender.SentEmails.Last().Code;

        var verifyRes = await h.EmailVerificationService.VerifyEmailAsync(
            new VerifyEmailRequest("dan@test.edu", secondCode));
        Assert.Contains("verified", verifyRes.Message, StringComparison.OrdinalIgnoreCase);
    }
}
