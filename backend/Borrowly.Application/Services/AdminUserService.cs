using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Common.Models;
using Borrowly.Application.Common.Security;
using Borrowly.Application.DTOs.Admin;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Borrowly.Application.Services;

public sealed class AdminUserService : IAdminUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IEmailVerificationService _emailVerificationService;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ILogger<AdminUserService> _logger;
    private readonly INotificationService? _notificationService;
    private readonly IRealtimeSessionRevoker? _sessionRevoker;

    public AdminUserService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IEmailVerificationService emailVerificationService,
        IPasswordHasherService passwordHasher,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        ILogger<AdminUserService> logger,
        INotificationService? notificationService = null,
        IRealtimeSessionRevoker? sessionRevoker = null)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _emailVerificationService = emailVerificationService;
        _passwordHasher = passwordHasher;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
        _logger = logger;
        _notificationService = notificationService;
        _sessionRevoker = sessionRevoker;
    }

    public async Task<AdminDashboardStatsResponse> GetDashboardStatsAsync(CancellationToken ct = default)
    {
        var stats = await _userRepository.GetUserStatsAsync(ct);
        return new AdminDashboardStatsResponse(
            stats.TotalUsers,
            stats.ActiveUsers,
            stats.SuspendedUsers,
            stats.AdminCount,
            stats.StudentCount,
            stats.UnverifiedUsers);
    }

    public async Task<PagedResult<AdminUserListItemResponse>> GetUsersPagedAsync(
        AdminUserQuery query,
        CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var (items, totalCount) = await _userRepository.GetPagedUsersAsync(
            query.Search?.Trim(),
            query.Role,
            query.Status?.Trim(),
            page,
            pageSize,
            ct);

        var mapped = items.Select(MapListItem).ToList();
        return new PagedResult<AdminUserListItemResponse>(mapped, totalCount, page, pageSize);
    }

    public async Task<AdminUserDetailResponse> GetUserDetailsAsync(int userId, CancellationToken ct = default)
    {
        var user = await GetActiveTargetUserOrThrowAsync(userId, ct);
        return MapDetail(user);
    }

    public async Task<AdminUserDetailResponse> CreateUserAsync(
        AdminCreateUserRequest request,
        int actingAdminId,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await GetActingAdminOrThrowAsync(actingAdminId, ct);

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            throw new DomainValidationException(
                "Full name is required and must not exceed 100 characters.",
                "INVALID_FULL_NAME");

        var normalizedEmail = InputValidationHelper.NormalizeEmail(request.Email);
        var normalizedPhone = InputValidationHelper.NormalizePhoneNumber(request.PhoneNumber);
        InputValidationHelper.ValidatePasswordStrength(request.Password, normalizedEmail, fullName);

        if (!Enum.IsDefined(request.Role))
            throw new DomainValidationException("Invalid user role specified.", "INVALID_ROLE");

        if (await _userRepository.ExistsByEmailAsync(normalizedEmail, ct: ct))
            throw new ConflictException("An account with this email already exists.", "EMAIL_ALREADY_EXISTS");

        if (await _userRepository.ExistsByPhoneAsync(normalizedPhone, ct: ct))
            throw new ConflictException("An account with this phone number already exists.", "PHONE_ALREADY_EXISTS");

        var now = _dateTimeProvider.UtcNow;
        var user = new User(
            fullName,
            normalizedEmail,
            "PENDING_PASSWORD_HASH",
            normalizedPhone,
            request.Role);

        var passwordHash = _passwordHasher.HashPassword(user, request.Password);
        user.ChangePassword(passwordHash, now);

        if (request.MarkEmailVerified)
        {
            user.MarkEmailVerified(now);
            await _userRepository.AddAsync(user, ct);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        else
        {
            await _unitOfWork.ExecuteInTransactionAsync(async innerCt =>
            {
                await _userRepository.AddAsync(user, innerCt);
                await _unitOfWork.SaveChangesAsync(innerCt);
                await _emailVerificationService.SendVerificationCodeAsync(user, innerCt);
            }, ct);
        }

        _logger.LogInformation(
            "Admin {AdminId} created user {TargetUserId} with role {Role}.",
            actingAdminId,
            user.UserId,
            user.Role);

        return MapDetail(user);
    }

    public async Task<AdminUserDetailResponse> UpdateUserRoleAsync(
        int userId,
        UserRole newRole,
        int actingAdminId,
        CancellationToken ct = default)
    {
        if (!Enum.IsDefined(newRole))
            throw new DomainValidationException("Invalid user role specified.", "INVALID_ROLE");

        var actingAdmin = await GetActingAdminOrThrowAsync(actingAdminId, ct);
        var target = await GetActiveTargetUserOrThrowAsync(userId, ct);

        if (actingAdmin.UserId == target.UserId && target.Role != newRole)
            throw new DomainValidationException(
                "You cannot change your own role.",
                "SELF_ROLE_CHANGE_FORBIDDEN");

        if (target.Role == UserRole.Admin && newRole != UserRole.Admin)
        {
            var adminCount = await _userRepository.CountActiveAdminsAsync(ct);
            if (adminCount <= 1)
                throw new DomainValidationException(
                    "Cannot demote the last active administrator.",
                    "LAST_ADMIN_PROTECTED");
        }

        var now = _dateTimeProvider.UtcNow;
        target.UpdateRole(newRole, actingAdmin, now);
        await RevokeAllActiveTokensAsync(target.UserId, now, $"Role changed to {newRole}", ct);
        await _unitOfWork.SaveChangesAsync(ct);
        _sessionRevoker?.Revoke(target.UserId);

        if (_notificationService is not null)
        {
            await _notificationService.NotifySystemAsync(
                target.UserId,
                NotificationType.AccountNotice,
                "Account Role Updated",
                $"Your Borrowly account role was updated to {newRole}.",
                "User",
                target.UserId,
                actingAdminId,
                ct);
        }

        _logger.LogInformation(
            "Admin {AdminId} changed user {TargetUserId} role to {Role}.",
            actingAdminId,
            target.UserId,
            newRole);

        return MapDetail(target);
    }

    public async Task<AdminUserDetailResponse> SuspendUserAsync(
        int userId,
        string reason,
        int actingAdminId,
        CancellationToken ct = default)
    {
        var actingAdmin = await GetActingAdminOrThrowAsync(actingAdminId, ct);
        var target = await GetActiveTargetUserOrThrowAsync(userId, ct);

        if (actingAdmin.UserId == target.UserId)
            throw new DomainValidationException("You cannot suspend your own account.", "SELF_SUSPEND_FORBIDDEN");

        if (target.Role == UserRole.Admin)
            throw new DomainValidationException(
                "Administrator accounts cannot be suspended directly. Demote the account first.",
                "ADMIN_SUSPEND_FORBIDDEN");

        if (target.IsSuspended)
            throw new DomainValidationException("This user account is already suspended.", "ALREADY_SUSPENDED");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainValidationException("A suspension reason is required.", "REASON_REQUIRED");

        var now = _dateTimeProvider.UtcNow;
        target.Suspend(actingAdmin, reason);
        await RevokeAllActiveTokensAsync(target.UserId, now, "Account suspended by administrator", ct);
        await _unitOfWork.SaveChangesAsync(ct);
        _sessionRevoker?.Revoke(target.UserId);

        _logger.LogInformation(
            "Admin {AdminId} suspended user {TargetUserId}.",
            actingAdminId,
            target.UserId);

        return MapDetail(target);
    }

    public async Task<AdminUserDetailResponse> ReactivateUserAsync(
        int userId,
        int actingAdminId,
        CancellationToken ct = default)
    {
        await GetActingAdminOrThrowAsync(actingAdminId, ct);
        var target = await GetActiveTargetUserOrThrowAsync(userId, ct);

        if (!target.IsSuspended)
            throw new DomainValidationException("This user account is not suspended.", "NOT_SUSPENDED");

        var now = _dateTimeProvider.UtcNow;
        target.Reactivate();
        target.ResetLoginFailures(now);
        await _unitOfWork.SaveChangesAsync(ct);

        if (_notificationService is not null)
        {
            await _notificationService.NotifySystemAsync(
                target.UserId,
                NotificationType.AccountNotice,
                "Account Reactivated",
                "Your Borrowly account has been reactivated by an administrator.",
                "User",
                target.UserId,
                actingAdminId,
                ct);
        }

        _logger.LogInformation(
            "Admin {AdminId} reactivated user {TargetUserId}.",
            actingAdminId,
            target.UserId);

        return MapDetail(target);
    }

    public async Task<MessageResponse> DeleteUserAsync(
        int userId,
        int actingAdminId,
        CancellationToken ct = default)
    {
        var actingAdmin = await GetActingAdminOrThrowAsync(actingAdminId, ct);
        var target = await GetActiveTargetUserOrThrowAsync(userId, ct);

        if (actingAdmin.UserId == target.UserId)
            throw new DomainValidationException("You cannot remove your own account.", "SELF_DELETE_FORBIDDEN");

        if (target.Role == UserRole.Admin)
            throw new DomainValidationException(
                "Administrator accounts cannot be removed directly. Demote the account first.",
                "ADMIN_DELETE_FORBIDDEN");

        var now = _dateTimeProvider.UtcNow;
        target.SoftDelete(actingAdmin, now);
        await RevokeAllActiveTokensAsync(target.UserId, now, "Account removed by administrator", ct);
        await _unitOfWork.SaveChangesAsync(ct);
        _sessionRevoker?.Revoke(target.UserId);

        _logger.LogInformation(
            "Admin {AdminId} soft-deleted user {TargetUserId}.",
            actingAdminId,
            target.UserId);

        return new MessageResponse($"User '{target.FullName}' has been removed.");
    }

    private async Task<User> GetActingAdminOrThrowAsync(int actingAdminId, CancellationToken ct)
    {
        var admin = await _userRepository.GetActiveByIdAsync(actingAdminId, ct);
        if (admin is null)
            throw new AuthenticationFailedException("Acting administrator account not found.", "UNAUTHORIZED");

        if (admin.Role != UserRole.Admin)
            throw new ForbiddenAccessException("Administrator privileges are required.", "FORBIDDEN");

        return admin;
    }

    private async Task<User> GetActiveTargetUserOrThrowAsync(int userId, CancellationToken ct)
    {
        var target = await _userRepository.GetActiveByIdAsync(userId, ct);
        if (target is null)
            throw new ResourceNotFoundException($"User with ID {userId} was not found.", "USER_NOT_FOUND");

        return target;
    }

    private async Task RevokeAllActiveTokensAsync(
        int userId,
        DateTime utcNow,
        string reason,
        CancellationToken ct)
    {
        var activeTokens = await _refreshTokenRepository.GetActiveByUserIdAsync(userId, ct);
        foreach (var token in activeTokens)
        {
            token.Revoke(utcNow, reason);
        }
    }

    private static AdminUserListItemResponse MapListItem(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        user.PhoneNumber,
        user.Role.ToString(),
        user.IsEmailVerified,
        user.IsSuspended,
        user.SuspensionReason,
        user.LockoutEnd,
        user.CreatedAt,
        user.AuthProvider.ToString());

    private static AdminUserDetailResponse MapDetail(User user) => new(
        user.UserId,
        user.FullName,
        user.Email,
        user.PhoneNumber,
        user.Role.ToString(),
        user.IsEmailVerified,
        user.EmailVerifiedAt,
        user.IsSuspended,
        user.SuspensionReason,
        user.SuspendedAt,
        user.SuspendedByUserId,
        user.FailedLoginAttempts,
        user.LockoutEnd,
        user.CreatedAt,
        user.UpdatedAt,
        user.AuthProvider.ToString());
}
