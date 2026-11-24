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

public sealed class EmailVerificationService : IEmailVerificationService
{
    private readonly IUserRepository _userRepository;
    private readonly IEmailVerificationCodeRepository _codeRepository;
    private readonly IJwtTokenService _tokenService;
    private readonly IEmailSender _emailSender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly AuthSecurityOptions _securityOptions;
    private readonly ILogger<EmailVerificationService> _logger;

    public EmailVerificationService(
        IUserRepository userRepository,
        IEmailVerificationCodeRepository codeRepository,
        IJwtTokenService tokenService,
        IEmailSender emailSender,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IOptions<AuthSecurityOptions> securityOptions,
        ILogger<EmailVerificationService> logger)
    {
        _userRepository = userRepository;
        _codeRepository = codeRepository;
        _tokenService = tokenService;
        _emailSender = emailSender;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _securityOptions = securityOptions.Value;
        _logger = logger;
    }

    public async Task SendVerificationCodeAsync(User user, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = _dateTimeProvider.UtcNow;

        var activeCodes = await _codeRepository.GetActiveCodesAsync(
            user.UserId,
            VerificationPurpose.EmailVerification,
            ct);

        foreach (var existing in activeCodes)
        {
            existing.Invalidate(now);
        }

        var rawCode = _tokenService.GenerateNumericVerificationCode(6);
        var codeHash = _tokenService.HashVerificationCode(rawCode, user.UserId);
        var expiresAt = now.AddMinutes(_securityOptions.VerificationCodeExpiryMinutes);

        var verificationCode = new EmailVerificationCode(
            user.UserId,
            codeHash,
            VerificationPurpose.EmailVerification,
            expiresAt,
            now,
            _securityOptions.VerificationMaxAttempts);

        await _codeRepository.AddAsync(verificationCode, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        await _emailSender.SendEmailVerificationCodeAsync(
            user.Email,
            user.FullName,
            rawCode,
            _securityOptions.VerificationCodeExpiryMinutes,
            ct);

        _logger.LogInformation(
            "Verification code issued for user {UserId} expiring at {ExpiresAtUtc}.",
            user.UserId,
            expiresAt);
    }

    public async Task<MessageResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var trimmedCode = request.Code?.Trim() ?? string.Empty;

        if (trimmedCode.Length != 6 || !trimmedCode.All(char.IsDigit))
        {
            throw new DomainValidationException(
                "Verification code must be a 6-digit number.",
                "INVALID_VERIFICATION_CODE");
        }

        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);
        if (user is null || user.IsDeleted)
        {
            throw new DomainValidationException(
                "Invalid or expired verification code.",
                "INVALID_VERIFICATION_CODE");
        }

        if (user.IsEmailVerified)
        {
            return new MessageResponse("Your email address is already verified. You can log in now.");
        }

        var now = _dateTimeProvider.UtcNow;
        var latestCode = await _codeRepository.GetLatestActiveCodeAsync(
            user.UserId,
            VerificationPurpose.EmailVerification,
            ct);

        if (latestCode is null)
        {
            throw new DomainValidationException(
                "No active verification code was found. Please request a new code.",
                "INVALID_VERIFICATION_CODE");
        }

        if (latestCode.IsExpired(now))
        {
            latestCode.Invalidate(now);
            await _unitOfWork.SaveChangesAsync(ct);

            throw new DomainValidationException(
                "This verification code has expired. Please request a new code.",
                "VERIFICATION_CODE_EXPIRED");
        }

        if (!latestCode.CanVerify(now))
        {
            throw new DomainValidationException(
                "Maximum verification attempts exceeded. Please request a new code.",
                "VERIFICATION_ATTEMPTS_EXCEEDED");
        }

        var submittedHash = _tokenService.HashVerificationCode(trimmedCode, user.UserId);
        if (!FixedTimeHashEquals(submittedHash, latestCode.CodeHash))
        {
            latestCode.RecordFailedAttempt();
            await _unitOfWork.SaveChangesAsync(ct);

            if (latestCode.HasExceededAttempts)
            {
                throw new DomainValidationException(
                    "Maximum verification attempts exceeded. Please request a new code.",
                    "VERIFICATION_ATTEMPTS_EXCEEDED");
            }

            throw new DomainValidationException(
                "Invalid verification code. Please check the code and try again.",
                "INVALID_VERIFICATION_CODE");
        }

        latestCode.MarkUsed(now);
        user.MarkEmailVerified(now);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Email verified successfully for user {UserId}.", user.UserId);

        return new MessageResponse("Email verified successfully! You can now log in.");
    }

    public async Task<MessageResponse> ResendVerificationCodeAsync(
        ResendVerificationRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var user = await _userRepository.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || user.IsDeleted || user.IsSuspended)
        {
            return new MessageResponse(
                "If an unverified account exists for this email, a new verification code has been sent.");
        }

        if (user.IsEmailVerified)
        {
            return new MessageResponse("This email address is already verified. You can log in.");
        }

        var now = _dateTimeProvider.UtcNow;
        var cooldownThreshold = now.AddSeconds(-_securityOptions.VerificationResendCooldownSeconds);
        var recentCode = await _codeRepository.GetLatestCodeCreatedAfterAsync(
            user.UserId,
            VerificationPurpose.EmailVerification,
            cooldownThreshold,
            ct);

        if (recentCode is not null)
        {
            var secondsRemaining = Math.Max(
                1,
                (int)Math.Ceiling((recentCode.CreatedAt.AddSeconds(_securityOptions.VerificationResendCooldownSeconds) - now).TotalSeconds));

            throw new TooManyRequestsException(
                $"Please wait {secondsRemaining} seconds before requesting another verification code.",
                "RESEND_COOLDOWN");
        }

        await _unitOfWork.ExecuteInTransactionAsync(
            async innerCt => await SendVerificationCodeAsync(user, innerCt),
            ct);

        return new MessageResponse(
            "A new verification code has been sent to your email address.");
    }

    private static bool FixedTimeHashEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        return leftBytes.Length == rightBytes.Length
            && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
