using System.Security.Cryptography;
using System.Text;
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

public sealed class PasswordResetService : IPasswordResetService
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailVerificationCodeRepository _codeRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IJwtTokenService _tokenService;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IEmailSender _emailSender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly AuthSecurityOptions _securityOptions;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        IUserRepository userRepository,
        IEmailVerificationCodeRepository codeRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IJwtTokenService tokenService,
        IPasswordHasherService passwordHasher,
        IEmailSender emailSender,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IOptions<AuthSecurityOptions> securityOptions,
        ILogger<PasswordResetService> logger)
    {
        _userRepository = userRepository;
        _codeRepository = codeRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _securityOptions = securityOptions.Value;
        _logger = logger;
    }

    public async Task<MessageResponse> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || user.IsDeleted || user.IsSuspended)
        {
            return new MessageResponse(
                "If an active account exists for this email address, a password reset code has been sent.");
        }

        var now = _dateTimeProvider.UtcNow;
        var cooldownThreshold = now.AddSeconds(-_securityOptions.VerificationResendCooldownSeconds);
        var recentCode = await _codeRepository.GetLatestCodeCreatedAfterAsync(
            user.UserId,
            VerificationPurpose.PasswordReset,
            cooldownThreshold,
            ct);

        if (recentCode is not null)
        {
            var secondsRemaining = Math.Max(
                1,
                (int)Math.Ceiling((recentCode.CreatedAt.AddSeconds(_securityOptions.VerificationResendCooldownSeconds) - now).TotalSeconds));

            throw new TooManyRequestsException(
                $"Please wait {secondsRemaining} seconds before requesting another password reset code.",
                "RESET_COOLDOWN");
        }

        await _unitOfWork.ExecuteInTransactionAsync(async innerCt =>
        {
            var activeCodes = await _codeRepository.GetActiveCodesAsync(
                user.UserId,
                VerificationPurpose.PasswordReset,
                innerCt);

            foreach (var existing in activeCodes)
            {
                existing.Invalidate(now);
            }

            var rawCode = _tokenService.GenerateNumericVerificationCode(6);
            var codeHash = _tokenService.HashVerificationCode(rawCode, user.UserId);
            var expiresAt = now.AddMinutes(_securityOptions.VerificationCodeExpiryMinutes);

            var resetCode = new EmailVerificationCode(
                user.UserId,
                codeHash,
                VerificationPurpose.PasswordReset,
                expiresAt,
                now,
                _securityOptions.VerificationMaxAttempts);

            await _codeRepository.AddAsync(resetCode, innerCt);
            await _unitOfWork.SaveChangesAsync(innerCt);

            await _emailSender.SendPasswordResetCodeAsync(
                user.Email,
                user.FullName,
                rawCode,
                _securityOptions.VerificationCodeExpiryMinutes,
                innerCt);
        }, ct);

        _logger.LogInformation("Issued password reset code for user {UserId}.", user.UserId);

        return new MessageResponse(
            "If an active account exists for this email address, a password reset code has been sent.");
    }

    public async Task<MessageResponse> VerifyResetCodeAsync(
        VerifyResetCodeRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await ValidateResetCodeCoreAsync(request.Email, request.Code, ct);
        return new MessageResponse("Reset code verified. Enter your new password below.");
    }

    public async Task<MessageResponse> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (user, codeEntity) = await ValidateResetCodeCoreAsync(request.Email, request.Code, ct);

        InputValidationHelper.ValidatePasswordStrength(
            request.NewPassword,
            user.Email,
            user.FullName);

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            throw new DomainValidationException("Passwords do not match.", "PASSWORD_MISMATCH");

        var now = _dateTimeProvider.UtcNow;
        var newHash = _passwordHasher.HashPassword(user, request.NewPassword);

        codeEntity.MarkUsed(now);
        user.ChangePassword(newHash, now);
        user.ResetLoginFailures(now);

        if (!user.IsEmailVerified)
        {
            user.MarkEmailVerified(now);
        }

        var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(user.UserId, ct);
        foreach (var token in activeTokens)
        {
            token.Revoke(now, "Password reset");
        }

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Password reset completed for user {UserId}; active sessions revoked.", user.UserId);

        return new MessageResponse("Your password has been reset successfully. You can now log in.");
    }

    private async Task<(User User, EmailVerificationCode Code)> ValidateResetCodeCoreAsync(
        string email,
        string code,
        CancellationToken ct)
    {
        var normalizedEmail = InputValidationHelper.NormalizeEmail(email);
        var trimmedCode = code?.Trim() ?? string.Empty;

        if (trimmedCode.Length != 6 || !trimmedCode.All(char.IsDigit))
        {
            throw new DomainValidationException(
                "Reset code must be a 6-digit number.",
                "INVALID_RESET_CODE");
        }

        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);
        if (user is null || user.IsDeleted || user.IsSuspended)
        {
            throw new DomainValidationException(
                "Invalid or expired password reset code.",
                "INVALID_RESET_CODE");
        }

        var now = _dateTimeProvider.UtcNow;
        var latestCode = await _codeRepository.GetLatestActiveCodeAsync(
            user.UserId,
            VerificationPurpose.PasswordReset,
            ct);

        if (latestCode is null)
        {
            throw new DomainValidationException(
                "No active password reset code was found. Please request a new code.",
                "INVALID_RESET_CODE");
        }

        if (latestCode.IsExpired(now))
        {
            latestCode.Invalidate(now);
            await _unitOfWork.SaveChangesAsync(ct);

            throw new DomainValidationException(
                "This password reset code has expired. Please request a new one.",
                "RESET_CODE_EXPIRED");
        }

        if (!latestCode.CanVerify(now))
        {
            throw new DomainValidationException(
                "Maximum reset code attempts exceeded. Please request a new code.",
                "RESET_ATTEMPTS_EXCEEDED");
        }

        var submittedHash = _tokenService.HashVerificationCode(trimmedCode, user.UserId);
        if (!FixedTimeHashEquals(submittedHash, latestCode.CodeHash))
        {
            latestCode.RecordFailedAttempt();
            await _unitOfWork.SaveChangesAsync(ct);

            if (latestCode.HasExceededAttempts)
            {
                throw new DomainValidationException(
                    "Maximum reset code attempts exceeded. Please request a new code.",
                    "RESET_ATTEMPTS_EXCEEDED");
            }

            throw new DomainValidationException(
                "Invalid password reset code. Please check the code and try again.",
                "INVALID_RESET_CODE");
        }

        return (user, latestCode);
    }

    private static bool FixedTimeHashEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length
            && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
