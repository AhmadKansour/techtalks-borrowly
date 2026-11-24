using Borrowly.Domain.Enums;

namespace Borrowly.Application.DTOs.Admin;

public sealed record AdminUserQuery(
    string? Search = null,
    UserRole? Role = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 10);

public sealed record AdminCreateUserRequest(
    string FullName,
    string Email,
    string PhoneNumber,
    string Password,
    UserRole Role,
    bool MarkEmailVerified = true);

public sealed record AdminUpdateRoleRequest(
    UserRole Role);

public sealed record AdminSuspendUserRequest(
    string Reason);

public sealed record AdminUserListItemResponse(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsEmailVerified,
    bool IsSuspended,
    string? SuspensionReason,
    DateTime? LockoutEnd,
    DateTime CreatedAt,
    string AuthProvider = "Local");

public sealed record AdminUserDetailResponse(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsEmailVerified,
    DateTime? EmailVerifiedAt,
    bool IsSuspended,
    string? SuspensionReason,
    DateTime? SuspendedAt,
    int? SuspendedByUserId,
    int FailedLoginAttempts,
    DateTime? LockoutEnd,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string AuthProvider = "Local");

public sealed record AdminDashboardStatsResponse(
    int TotalUsers,
    int ActiveUsers,
    int SuspendedUsers,
    int AdminCount,
    int StudentCount,
    int UnverifiedUsers);
