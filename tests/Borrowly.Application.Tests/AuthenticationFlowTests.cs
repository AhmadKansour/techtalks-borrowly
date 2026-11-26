using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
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

        var reg = await h.AuthService.RegisterAsync(new RegisterRequest(
            "Alice Student",
            "Alice@University.edu",
            "96170123456",
            "UniqueBorrow!99",
            "UniqueBorrow!99"));

        Assert.True(reg.RequiresEmailVerification);
        var user = await h.UserRepository.GetByIdAsync(reg.UserId);
        Assert.NotNull(user);
        Assert.Equal(UserRole.Student, user.Role);
        Assert.False(user.IsEmailVerified);

        var sent = Assert.Single(h.EmailSender.SentEmails);
        Assert.Equal("alice@university.edu", sent.Email);
        Assert.Equal("EmailVerification", sent.Purpose);
        Assert.Equal(6, sent.Code.Length);

        var unverifiedEx = await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("alice@university.edu", "UniqueBorrow!99"), "127.0.0.1"));
        Assert.Equal("EMAIL_NOT_VERIFIED", unverifiedEx.Code);

        await h.EmailVerificationService.VerifyEmailAsync(
            new VerifyEmailRequest("alice@university.edu", sent.Code));

        Assert.True(user.IsEmailVerified);

        var auth = await h.AuthService.LoginAsync(
            new LoginRequest("alice@university.edu", "UniqueBorrow!99"),
            "127.0.0.1",
            "Mozilla/5.0 TestAgent");

        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
        Assert.Equal("Student", auth.User.Role);

        h.Clock.Advance(TimeSpan.FromMinutes(10));
        var refreshed = await h.AuthService.RefreshTokenAsync(auth.RefreshToken, "127.0.0.1", "Mozilla/5.0 TestAgent");

        Assert.NotEqual(auth.RefreshToken, refreshed.RefreshToken);

        await h.AuthService.LogoutAsync(auth.User.UserId, refreshed.RefreshToken);
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(refreshed.RefreshToken, "127.0.0.1"));
    }

    [Fact]
    public async Task GoogleSignIn_ProvisionsVerifiedStudent_AndRejectsAutomaticLinking()
    {
        var h = new AuthTestHarness();
        h.GoogleValidator.ValidTokens["google-id-token-new"] = new GoogleUserInfo(
            "google-sub-1001",
            "Sami.Google@gmail.com",
            "Sami Google",
            EmailVerified: true);

        var googleAuth = await h.AuthService.LoginWithGoogleAsync(
            new GoogleLoginRequest("google-id-token-new"),
            "127.0.0.1",
            "Chrome");

        Assert.Equal("Google", googleAuth.User.AuthProvider);
        Assert.False(googleAuth.User.HasPassword);
        Assert.True(googleAuth.User.IsEmailVerified);
        Assert.Null(googleAuth.User.PhoneNumber);
        Assert.Equal("Student", googleAuth.User.Role);

        // Existing password-based accounts must not be linked automatically
        var local = await h.SeedVerifiedUserAsync("Maya Local", "maya@gmail.com", "96170999111", "MayaVault!77", UserRole.Student);
        h.GoogleValidator.ValidTokens["google-id-token-maya"] = new GoogleUserInfo(
            "google-sub-maya",
            "maya@gmail.com",
            "Maya Local",
            EmailVerified: true);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            h.AuthService.LoginWithGoogleAsync(
                new GoogleLoginRequest("google-id-token-maya"),
                "127.0.0.1",
                "Chrome"));

        Assert.Null(local.ExternalProviderId);

        var returningAuth = await h.AuthService.LoginWithGoogleAsync(
            new GoogleLoginRequest("google-id-token-new"),
            "127.0.0.1",
            "Chrome");

        Assert.Equal(googleAuth.User.UserId, returningAuth.User.UserId);
        Assert.Equal("Google", returningAuth.User.AuthProvider);
    }

    [Fact]
    public async Task ForgotPassword_VerifyResetCode_ResetPassword_UpdatesPasswordAndRevokesSessions()
    {
        var h = new AuthTestHarness();
        var user = await h.SeedVerifiedUserAsync("Nadia", "nadia@test.edu", "96171555444", "InitialVault!22", UserRole.Student);
        var login = await h.AuthService.LoginAsync(new LoginRequest("nadia@test.edu", "InitialVault!22"), "127.0.0.1");

        // 1. Request reset code
        await h.PasswordResetService.ForgotPasswordAsync(new ForgotPasswordRequest("nadia@test.edu"));
        var sentReset = Assert.Single(h.EmailSender.SentEmails, e => e.Purpose == "PasswordReset");

        // 2. Check reset code (step 2 verification without consuming)
        var verifyCheck = await h.PasswordResetService.VerifyResetCodeAsync(
            new VerifyResetCodeRequest("nadia@test.edu", sentReset.Code));
        Assert.Contains("verified", verifyCheck.Message, StringComparison.OrdinalIgnoreCase);

        // 3. Reset password + confirmation
        await h.PasswordResetService.ResetPasswordAsync(new ResetPasswordRequest(
            "nadia@test.edu",
            sentReset.Code,
            "RotatedVault!88",
            "RotatedVault!88"));

        // Old refresh token is revoked
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(login.RefreshToken, "127.0.0.1"));

        // Code cannot be reused
        await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.PasswordResetService.ResetPasswordAsync(new ResetPasswordRequest(
                "nadia@test.edu",
                sentReset.Code,
                "AnotherVault!99",
                "AnotherVault!99")));

        // New password works
        var postResetLogin = await h.AuthService.LoginAsync(
            new LoginRequest("nadia@test.edu", "RotatedVault!88"),
            "127.0.0.1");
        Assert.False(string.IsNullOrWhiteSpace(postResetLogin.AccessToken));
        Assert.True(user.IsEmailVerified);
    }

    [Fact]
    public async Task Register_RejectsCommonPasswords_PersonalInfo_AndHoneypotBots()
    {
        var h = new AuthTestHarness();

        // Honeypot trigger
        var botEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.AuthService.RegisterAsync(new RegisterRequest(
                "Bot User", "bot@test.edu", "96170111222", "StrongVault!99", "StrongVault!99", Website: "https://spam.example")));
        Assert.Equal("BOT_DETECTED", botEx.Code);

        // Breached/common password rejected
        var commonEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.AuthService.RegisterAsync(new RegisterRequest(
                "Layla", "layla@test.edu", "96170111333", "Password123", "Password123")));
        Assert.Equal("COMMON_PASSWORD_REJECTED", commonEx.Code);

        // Password containing email local-part rejected
        var infoEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.AuthService.RegisterAsync(new RegisterRequest(
                "Layla Haddad", "laylahaddad@test.edu", "96170111444", "MyLaylaHaddad99", "MyLaylaHaddad99")));
        Assert.Equal("PASSWORD_CONTAINS_PERSONAL_INFO", infoEx.Code);
    }

    [Fact]
    public async Task RefreshTokenReuse_RevokesAllUserSessions_AndRotatesSecurityStamp()
    {
        var h = new AuthTestHarness();
        var user = await h.SeedVerifiedUserAsync("Bob", "bob@test.edu", "96171222333", "VaultPass!123", UserRole.Student);
        var stampBefore = user.SecurityStamp;

        var login = await h.AuthService.LoginAsync(new LoginRequest("bob@test.edu", "VaultPass!123"), "127.0.0.1");
        var rotated = await h.AuthService.RefreshTokenAsync(login.RefreshToken, "127.0.0.1");

        var reuseEx = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(login.RefreshToken, "10.0.0.99"));
        Assert.Equal("TOKEN_REUSE_DETECTED", reuseEx.Code);

        Assert.NotEqual(stampBefore, user.SecurityStamp);
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(rotated.RefreshToken, "127.0.0.1"));
    }

    [Fact]
    public async Task Login_LocksAccountAfterMaxFailedAttempts()
    {
        var h = new AuthTestHarness();
        await h.SeedVerifiedUserAsync("Cara", "cara@test.edu", "96176444555", "VaultPass!123", UserRole.Student);

        for (var i = 0; i < 4; i++)
        {
            await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
                h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "WrongPass!9"), "127.0.0.1"));
        }

        var lockoutEx = await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "WrongPass!9"), "127.0.0.1"));
        Assert.Equal("ACCOUNT_LOCKED", lockoutEx.Code);

        await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "VaultPass!123"), "127.0.0.1"));

        h.Clock.Advance(TimeSpan.FromMinutes(16));
        var success = await h.AuthService.LoginAsync(new LoginRequest("cara@test.edu", "VaultPass!123"), "127.0.0.1");
        Assert.NotNull(success.AccessToken);
    }

    [Fact]
    public async Task VerifyEmail_EnforcesExpiration_AndResendCooldown()
    {
        var h = new AuthTestHarness();
        await h.AuthService.RegisterAsync(new RegisterRequest(
            "Dan", "dan@test.edu", "96178111222", "VaultPass!123", "VaultPass!123"));

        var firstCode = h.EmailSender.SentEmails.Single().Code;

        var cooldownEx = await Assert.ThrowsAsync<TooManyRequestsException>(() =>
            h.EmailVerificationService.ResendVerificationCodeAsync(new ResendVerificationRequest("dan@test.edu")));
        Assert.Equal("RESEND_COOLDOWN", cooldownEx.Code);

        h.Clock.Advance(TimeSpan.FromMinutes(11));
        var expiredEx = await Assert.ThrowsAsync<DomainValidationException>(() =>
            h.EmailVerificationService.VerifyEmailAsync(new VerifyEmailRequest("dan@test.edu", firstCode)));
        Assert.Equal("VERIFICATION_CODE_EXPIRED", expiredEx.Code);

        await h.EmailVerificationService.ResendVerificationCodeAsync(new ResendVerificationRequest("dan@test.edu"));
        var secondCode = h.EmailSender.SentEmails.Last().Code;

        var verifyRes = await h.EmailVerificationService.VerifyEmailAsync(
            new VerifyEmailRequest("dan@test.edu", secondCode));
        Assert.Contains("verified", verifyRes.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ActiveSessions_CanBeListedRevokedAndSignedOutGlobally()
    {
        var h = new AuthTestHarness();
        var user = await h.SeedVerifiedUserAsync("Ziad", "ziad@test.edu", "96170222333", "ZiadVault!44", UserRole.Student);

        var s1 = await h.AuthService.LoginAsync(new LoginRequest("ziad@test.edu", "ZiadVault!44"), "10.0.0.1", "Safari iOS");
        var s2 = await h.AuthService.LoginAsync(new LoginRequest("ziad@test.edu", "ZiadVault!44"), "10.0.0.2", "Edge Windows");

        var sessions = await h.ProfileService.GetActiveSessionsAsync(user.UserId, s2.RefreshToken);
        Assert.Equal(2, sessions.Count);
        Assert.Single(sessions, s => s.IsCurrent);

        var nonCurrent = sessions.Single(s => !s.IsCurrent);
        await h.ProfileService.RevokeSessionAsync(user.UserId, nonCurrent.RefreshTokenId);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(s1.RefreshToken, "10.0.0.1"));

        var stampBefore = user.SecurityStamp;
        await h.AuthService.LogoutAllAsync(user.UserId);
        Assert.NotEqual(stampBefore, user.SecurityStamp);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            h.AuthService.RefreshTokenAsync(s2.RefreshToken, "10.0.0.2"));
    }
}
