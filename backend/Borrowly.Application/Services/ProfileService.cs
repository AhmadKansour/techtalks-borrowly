using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Common.Security;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.DTOs.Profile;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Borrowly.Application.Services;

public sealed class ProfileService : IProfileService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasherService passwordHasher,
        IJwtTokenService jwtTokenService,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ILogger<ProfileService> logger)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
    }

    public async Task<UserProfileResponse> GetProfileAsync(int userId, CancellationToken ct = default)
    {
        var user = await GetActiveUserOrThrowAsync(userId, ct);
        return MapProfile(user);
    }

    public async Task<UserProfileResponse> UpdateProfileAsync(
        int userId,
        UpdateProfileRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await GetActiveUserOrThrowAsync(userId, ct);

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            throw new DomainValidationException(
                "Full name is required and must not exceed 100 characters.",
                "INVALID_FULL_NAME");

        string? normalizedPhone = null;
        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            normalizedPhone = InputValidationHelper.NormalizePhoneNumber(request.PhoneNumber);

            if (await _userRepository.ExistsByPhoneAsync(normalizedPhone, excludeUserId: userId, ct: ct))
                throw new ConflictException(
                    "This phone number is already associated with another account.",
                    "PHONE_ALREADY_EXISTS");
        }
        else if (user.AuthProvider == AuthProvider.Local && !string.IsNullOrWhiteSpace(user.PhoneNumber))
        {
            throw new DomainValidationException("Phone number is required.", "PHONE_REQUIRED");
        }

        user.UpdateProfile(fullName, normalizedPhone, _dateTimeProvider.UtcNow);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} updated their profile.", userId);

        return MapProfile(user);
    }

    public async Task<MessageResponse> ChangePasswordAsync(
        int userId,
        ChangePasswordRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await GetActiveUserOrThrowAsync(userId, ct);

        InputValidationHelper.ValidatePasswordStrength(
            request.NewPassword,
            user.Email,
            user.FullName);

        if (!string.Equals(request.NewPassword, request.ConfirmNewPassword, StringComparison.Ordinal))
            throw new DomainValidationException("New passwords do not match.", "PASSWORD_MISMATCH");

        if (user.HasPassword)
        {
            if (string.IsNullOrEmpty(request.CurrentPassword))
                throw new DomainValidationException("Current password is required.", "CURRENT_PASSWORD_REQUIRED");

            if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
                throw new DomainValidationException(
                    "New password must be different from your current password.",
                    "PASSWORD_REUSE");

            if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
                throw new AuthenticationFailedException(
                    "Current password is incorrect.",
                    "INVALID_CURRENT_PASSWORD");
        }

        var now = _dateTimeProvider.UtcNow;
        var newHash = _passwordHasher.HashPassword(user, request.NewPassword);
        user.ChangePassword(newHash, now);

        var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(userId, ct);
        foreach (var token in activeTokens)
        {
            token.Revoke(now, "Password changed");
        }

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("User {UserId} updated password; active sessions revoked.", userId);

        return new MessageResponse("Password updated successfully. Please log in again with your new password.");
    }

    public async Task<IReadOnlyList<ActiveSessionResponse>> GetActiveSessionsAsync(
        int userId,
        string? currentRefreshToken = null,
        CancellationToken ct = default)
    {
        await GetActiveUserOrThrowAsync(userId, ct);

        var now = _dateTimeProvider.UtcNow;
        var currentHash = !string.IsNullOrWhiteSpace(currentRefreshToken)
            ? _jwtTokenService.HashToken(currentRefreshToken.Trim())
            : null;

        var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(userId, ct);

        return activeTokens
            .Where(t => t.IsActive(now))
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new ActiveSessionResponse(
                t.RefreshTokenId,
                t.CreatedAt,
                t.ExpiresAt,
                t.CreatedByIp,
                t.UserAgent,
                currentHash is not null && string.Equals(t.TokenHash, currentHash, StringComparison.Ordinal)))
            .ToList();
    }

    public async Task<MessageResponse> RevokeSessionAsync(
        int userId,
        int sessionId,
        CancellationToken ct = default)
    {
        await GetActiveUserOrThrowAsync(userId, ct);

        var token = await _refreshTokenRepository.GetByIdAsync(sessionId, ct);
        if (token is null || token.UserId != userId)
            throw new ResourceNotFoundException("Session was not found.", "SESSION_NOT_FOUND");

        if (!token.IsRevoked)
        {
            token.Revoke(_dateTimeProvider.UtcNow, "Revoked by user from profile");
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return new MessageResponse("Session revoked successfully.");
    }

    private async Task<User> GetActiveUserOrThrowAsync(int userId, CancellationToken ct)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, ct);
        if (user is null)
            throw new ResourceNotFoundException("User account not found.", "USER_NOT_FOUND");

        return user;
    }

    private static UserProfileResponse MapProfile(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        user.PhoneNumber,
        user.Role.ToString(),
        user.IsEmailVerified,
        user.EmailVerifiedAt,
        user.CreatedAt,
        user.UpdatedAt,
        user.AuthProvider.ToString(),
        user.HasPassword);
}
