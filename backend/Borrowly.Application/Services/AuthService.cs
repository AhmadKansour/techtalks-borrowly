using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Common.Security;
using Borrowly.Application.Common.Settings;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Borrowly.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IEmailVerificationService _emailVerificationService;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IGoogleTokenValidator _googleTokenValidator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly AuthSecurityOptions _securityOptions;
    private readonly ILogger<AuthService> _logger;

    private string? _dummyPasswordHash;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IEmailVerificationService emailVerificationService,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
        IGoogleTokenValidator googleTokenValidator,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IOptions<AuthSecurityOptions> securityOptions,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _emailVerificationService = emailVerificationService;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _googleTokenValidator = googleTokenValidator;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _securityOptions = securityOptions.Value;
        _logger = logger;
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Honeypot bot protection check
        if (!string.IsNullOrWhiteSpace(request.Website))
        {
            _logger.LogWarning("Rejected registration submission due to honeypot field trigger.");
            throw new DomainValidationException("Invalid registration request.", "BOT_DETECTED");
        }

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            throw new DomainValidationException(
                "Full name is required and must not exceed 100 characters.",
                "INVALID_FULL_NAME");

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var normalizedPhone = InputValidationHelper.NormalizePhoneNumber(request.PhoneNumber);

        InputValidationHelper.ValidatePasswordStrength(request.Password, normalizedEmail, fullName);
        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            throw new DomainValidationException("Passwords do not match.", "PASSWORD_MISMATCH");

        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, ct: ct))
            throw new ConflictException(
                "An account with this email address already exists.",
                "EMAIL_ALREADY_EXISTS");

        if (await _userRepository.ExistsByPhoneAsync(normalizedPhone, ct: ct))
            throw new ConflictException(
                "An account with this phone number already exists.",
                "PHONE_ALREADY_EXISTS");

        var now = _dateTimeProvider.UtcNow;

        // Public registration always creates a Student account.
        var user = new User(
            fullName,
            normalizedEmail,
            "PENDING_PASSWORD_HASH",
            normalizedPhone,
            UserRole.Student);

        var passwordHash = _passwordHasher.HashPassword(user, request.Password);
        user.ChangePassword(passwordHash, now);

        await _unitOfWork.ExecuteInTransactionAsync(async innerCt =>
        {
            await _userRepository.AddAsync(user, innerCt);
            await _unitOfWork.SaveChangesAsync(innerCt);
            await _emailVerificationService.SendVerificationCodeAsync(user, innerCt);
        }, ct);

        _logger.LogInformation("Registered student user {UserId} ({Email}).", user.UserId, user.Email);

        return new RegisterResponse(
            user.UserId,
            user.Email,
            user.FullName,
            RequiresEmailVerification: true,
            Message: $"Registration successful! We sent a 6-digit verification code to {user.Email}.");
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
            throw new DomainValidationException("Email and password are required.", "CREDENTIALS_REQUIRED");

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || user.IsDeleted || !user.HasPassword)
        {
            // Constant-work verification mitigates timing-based email enumeration.
            RunDummyPasswordCheck(request.Password);
            throw new AuthenticationFailedException("Invalid email or password.", "INVALID_CREDENTIALS");
        }

        var now = _dateTimeProvider.UtcNow;

        if (user.IsLockedOut(now))
        {
            _logger.LogWarning("Blocked login attempt for locked user {UserId}.", user.UserId);
            throw new TooManyRequestsException(
                "Your account is temporarily locked due to too many failed login attempts. Please try again later.",
                "ACCOUNT_LOCKED");
        }

        var isPasswordValid = _passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password);
        if (!isPasswordValid)
        {
            user.RecordFailedLogin(
                _securityOptions.MaxFailedLoginAttempts,
                TimeSpan.FromMinutes(_securityOptions.LockoutMinutes),
                now);

            await _unitOfWork.SaveChangesAsync(ct);

            if (user.IsLockedOut(now))
            {
                _logger.LogWarning(
                    "User {UserId} locked out after {Attempts} failed attempts.",
                    user.UserId,
                    user.FailedLoginAttempts);

                throw new TooManyRequestsException(
                    "Too many failed login attempts. Your account has been temporarily locked.",
                    "ACCOUNT_LOCKED");
            }

            throw new AuthenticationFailedException("Invalid email or password.", "INVALID_CREDENTIALS");
        }

        EnsureAccountCanSignIn(user);

        user.ResetLoginFailures(now);

        var response = await IssueSessionTokensAsync(user, ipAddress, userAgent, now, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} authenticated successfully.", user.UserId);
        return response;
    }

    public async Task<AuthResponse> LoginWithGoogleAsync(
        GoogleLoginRequest request,
        string? ipAddress,
        string? userAgent = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.IdToken))
            throw new DomainValidationException("Google ID token is required.", "GOOGLE_TOKEN_REQUIRED");

        var googleUser = await _googleTokenValidator.ValidateIdTokenAsync(request.IdToken.Trim(), ct);
        if (!googleUser.EmailVerified)
            throw new ForbiddenAccessException(
                "Your Google email address must be verified before signing in.",
                "GOOGLE_EMAIL_UNVERIFIED");

        var normalizedEmail = InputValidationHelper.NormalizeEmail(googleUser.Email);
        var now = _dateTimeProvider.UtcNow;

        var user = await _userRepository.GetByExternalProviderAsync(AuthProvider.Google, googleUser.Subject, ct)
            ?? await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is not null)
        {
            if (user.IsDeleted)
                throw new ForbiddenAccessException("This account is no longer active.", "ACCOUNT_INACTIVE");

            if (user.IsSuspended)
            {
                var reasonText = string.IsNullOrWhiteSpace(user.SuspensionReason)
                    ? "Please contact an administrator for assistance."
                    : $"Reason: {user.SuspensionReason}";

                throw new ForbiddenAccessException(
                    $"Your account has been suspended. {reasonText}",
                    "ACCOUNT_SUSPENDED");
            }

            if (user.ExternalProviderId is null)
            {
                throw new ForbiddenAccessException(
                    "Please sign in using your existing email and password.",
                    "ACCOUNT_LINK_REQUIRED");
            }
            else if (user.AuthProvider != AuthProvider.Google ||
                     !string.Equals(user.ExternalProviderId, googleUser.Subject, StringComparison.Ordinal))
            {
                throw new AuthenticationFailedException(
                    "Unable to verify linked Google account identity.",
                    "EXTERNAL_IDENTITY_MISMATCH");
            }

            user.ResetLoginFailures(now);
        }
        else
        {
            if (await _userRepository.ExistsByEmailAsync(normalizedEmail, ct: ct))
            {
                throw new ForbiddenAccessException(
                    "This email address is associated with a deactivated account.",
                    "ACCOUNT_INACTIVE");
            }

            var displayName = string.IsNullOrWhiteSpace(googleUser.FullName)
                ? normalizedEmail.Split('@')[0]
                : googleUser.FullName.Trim();

            if (displayName.Length > 100)
                displayName = displayName[..100];

            user = User.CreateExternalUser(
                displayName,
                normalizedEmail,
                AuthProvider.Google,
                googleUser.Subject,
                now);

            await _userRepository.AddAsync(user, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            _logger.LogInformation("Provisioned new Google student user {UserId} ({Email}).", user.UserId, user.Email);
        }

        var response = await IssueSessionTokensAsync(user, ipAddress, userAgent, now, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} signed in via Google.", user.UserId);
        return response;
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress,
        string? userAgent = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new AuthenticationFailedException("Refresh token is required.", "INVALID_REFRESH_TOKEN");

        var now = _dateTimeProvider.UtcNow;
        var tokenHash = _jwtTokenService.HashToken(refreshToken.Trim());
        var existingToken = await _refreshTokenRepository.GetByTokenHashWithUserAsync(tokenHash, ct);

        if (existingToken is null)
            throw new AuthenticationFailedException("Invalid refresh token.", "INVALID_REFRESH_TOKEN");

        if (existingToken.IsRevoked)
        {
            if (!string.IsNullOrEmpty(existingToken.ReplacedByTokenHash))
            {
                await RevokeAllActiveTokensForUserAsync(
                    existingToken.UserId,
                    now,
                    "Refresh token reuse detected",
                    ct);

                existingToken.User.RotateSecurityStamp(now);
                await _unitOfWork.SaveChangesAsync(ct);

                _logger.LogWarning(
                    "Refresh token reuse detected for user {UserId}. All active sessions revoked.",
                    existingToken.UserId);

                throw new AuthenticationFailedException(
                    "Your session is no longer valid. Please log in again.",
                    "TOKEN_REUSE_DETECTED");
            }

            throw new AuthenticationFailedException(
                "Refresh token has been revoked. Please log in again.",
                "REFRESH_TOKEN_REVOKED");
        }

        if (existingToken.IsExpired(now))
            throw new AuthenticationFailedException(
                "Refresh token has expired. Please log in again.",
                "REFRESH_TOKEN_EXPIRED");

        var user = existingToken.User;
        if (user.IsDeleted)
            throw new AuthenticationFailedException("Account is no longer active.", "ACCOUNT_INACTIVE");

        EnsureAccountCanSignIn(user);

        var (accessToken, accessExpiresAt) = _jwtTokenService.GenerateAccessToken(user);
        var (newRawRefresh, newRefreshHash, newRefreshExpiresAt) = _jwtTokenService.GenerateRefreshToken(now);

        existingToken.Revoke(now, "Rotated", newRefreshHash);

        var replacementToken = new RefreshToken(
            user.UserId,
            newRefreshHash,
            newRefreshExpiresAt,
            now,
            ipAddress,
            userAgent);

        await _refreshTokenRepository.AddAsync(replacementToken, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new AuthResponse(
            accessToken,
            accessExpiresAt,
            newRawRefresh,
            newRefreshExpiresAt,
            MapAuthUser(user));
    }

    public async Task LogoutAsync(int? currentUserId, string? refreshToken, CancellationToken ct = default)
    {
        var now = _dateTimeProvider.UtcNow;

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            var tokenHash = _jwtTokenService.HashToken(refreshToken.Trim());
            var token = await _refreshTokenRepository.GetByTokenHashWithUserAsync(tokenHash, ct);

            if (token is not null && !token.IsRevoked &&
                (!currentUserId.HasValue || token.UserId == currentUserId.Value))
            {
                token.Revoke(now, "User logged out");
                await _unitOfWork.SaveChangesAsync(ct);
            }

            return;
        }

        if (currentUserId.HasValue)
        {
            await RevokeAllActiveTokensForUserAsync(currentUserId.Value, now, "User logged out", ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
    }

    public async Task<MessageResponse> LogoutAllAsync(int userId, CancellationToken ct = default)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, ct);
        if (user is null)
            throw new ResourceNotFoundException("User account not found.", "USER_NOT_FOUND");

        var now = _dateTimeProvider.UtcNow;
        user.RotateSecurityStamp(now);
        await RevokeAllActiveTokensForUserAsync(userId, now, "User logged out from all devices", ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} revoked all active sessions and rotated security stamp.", userId);

        return new MessageResponse("All active sessions have been signed out.");
    }

    private void RunDummyPasswordCheck(string candidatePassword)
    {
        var dummyUser = new User("Timing Dummy", "dummy@borrowly.invalid", "DUMMY", "96170000000", UserRole.Student);
        _dummyPasswordHash ??= _passwordHasher.HashPassword(dummyUser, "DummyConstantWork#2026");
        _passwordHasher.VerifyPassword(dummyUser, _dummyPasswordHash, candidatePassword);
    }

    private static void EnsureAccountCanSignIn(User user)
    {
        if (user.IsSuspended)
        {
            var reasonText = string.IsNullOrWhiteSpace(user.SuspensionReason)
                ? "Please contact an administrator for assistance."
                : $"Reason: {user.SuspensionReason}";

            throw new ForbiddenAccessException(
                $"Your account has been suspended. {reasonText}",
                "ACCOUNT_SUSPENDED");
        }

        if (!user.IsEmailVerified)
        {
            throw new ForbiddenAccessException(
                "Please verify your email address before logging in.",
                "EMAIL_NOT_VERIFIED");
        }
    }

    private async Task<AuthResponse> IssueSessionTokensAsync(
        User user,
        string? ipAddress,
        string? userAgent,
        DateTime utcNow,
        CancellationToken ct)
    {
        var (accessToken, accessExpiresAt) = _jwtTokenService.GenerateAccessToken(user);
        var (rawRefresh, refreshHash, refreshExpiresAt) = _jwtTokenService.GenerateRefreshToken(utcNow);

        var refreshEntity = new RefreshToken(
            user.UserId,
            refreshHash,
            refreshExpiresAt,
            utcNow,
            ipAddress,
            userAgent);

        await _refreshTokenRepository.AddAsync(refreshEntity, ct);

        return new AuthResponse(
            accessToken,
            accessExpiresAt,
            rawRefresh,
            refreshExpiresAt,
            MapAuthUser(user));
    }

    private async Task RevokeAllActiveTokensForUserAsync(
        int userId,
        DateTime utcNow,
        string reason,
        CancellationToken ct)
    {
        var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(userId, ct);
        foreach (var activeToken in activeTokens)
        {
            activeToken.Revoke(utcNow, reason);
        }
    }

    private static AuthUserDto MapAuthUser(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        user.PhoneNumber,
        user.Role.ToString(),
        user.IsEmailVerified,
        user.AuthProvider.ToString(),
        user.HasPassword);
}
