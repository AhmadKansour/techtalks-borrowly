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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly AuthSecurityOptions _securityOptions;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IEmailVerificationService emailVerificationService,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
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
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _securityOptions = securityOptions.Value;
        _logger = logger;
    }

    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            throw new DomainValidationException(
                "Full name is required and must not exceed 100 characters.",
                "INVALID_FULL_NAME");

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var normalizedPhone = InputValidationHelper.NormalizePhoneNumber(request.PhoneNumber);

        InputValidationHelper.ValidatePasswordStrength(request.Password);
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
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
            throw new DomainValidationException("Email and password are required.", "CREDENTIALS_REQUIRED");

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || user.IsDeleted)
            throw new AuthenticationFailedException("Invalid email or password.", "INVALID_CREDENTIALS");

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

        user.ResetLoginFailures(now);

        var response = await IssueSessionTokensAsync(user, ipAddress, now, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} authenticated successfully.", user.UserId);
        return response;
    }

    public async Task<AuthResponse> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress,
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

        if (existingToken.IsExpired(now))
            throw new AuthenticationFailedException(
                "Refresh token has expired. Please log in again.",
                "REFRESH_TOKEN_EXPIRED");

        var user = existingToken.User;
        if (user.IsDeleted)
            throw new AuthenticationFailedException("Account is no longer active.", "ACCOUNT_INACTIVE");

        if (user.IsSuspended)
            throw new ForbiddenAccessException("Your account has been suspended.", "ACCOUNT_SUSPENDED");

        if (!user.IsEmailVerified)
            throw new ForbiddenAccessException("Email verification is required.", "EMAIL_NOT_VERIFIED");

        var (accessToken, accessExpiresAt) = _jwtTokenService.GenerateAccessToken(user);
        var (newRawRefresh, newRefreshHash, newRefreshExpiresAt) = _jwtTokenService.GenerateRefreshToken(now);

        existingToken.Revoke(now, "Rotated", newRefreshHash);

        var replacementToken = new RefreshToken(
            user.UserId,
            newRefreshHash,
            newRefreshExpiresAt,
            now,
            ipAddress);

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

    private async Task<AuthResponse> IssueSessionTokensAsync(
        User user,
        string? ipAddress,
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
            ipAddress);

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
        user.IsEmailVerified);
}
