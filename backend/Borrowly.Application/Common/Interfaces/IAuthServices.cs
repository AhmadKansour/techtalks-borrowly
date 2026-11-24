using Borrowly.Application.Common.Models;
using Borrowly.Application.DTOs.Admin;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.DTOs.Profile;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Common.Interfaces;

public interface IAuthService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    Task<AuthResponse> LoginAsync(
        LoginRequest request,
        string? ipAddress,
        string? userAgent = null,
        CancellationToken ct = default);

    Task<AuthResponse> LoginWithGoogleAsync(
        GoogleLoginRequest request,
        string? ipAddress,
        string? userAgent = null,
        CancellationToken ct = default);

    Task<AuthResponse> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress,
        string? userAgent = null,
        CancellationToken ct = default);

    Task LogoutAsync(int? currentUserId, string? refreshToken, CancellationToken ct = default);

    Task<MessageResponse> LogoutAllAsync(int userId, CancellationToken ct = default);
}

public interface IEmailVerificationService
{
    Task SendVerificationCodeAsync(User user, CancellationToken ct = default);

    Task<MessageResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default);

    Task<MessageResponse> ResendVerificationCodeAsync(ResendVerificationRequest request, CancellationToken ct = default);
}

public interface IPasswordResetService
{
    Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default);

    Task<MessageResponse> VerifyResetCodeAsync(VerifyResetCodeRequest request, CancellationToken ct = default);

    Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);
}

public interface IProfileService
{
    Task<UserProfileResponse> GetProfileAsync(int userId, CancellationToken ct = default);

    Task<UserProfileResponse> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default);

    Task<MessageResponse> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<ActiveSessionResponse>> GetActiveSessionsAsync(
        int userId,
        string? currentRefreshToken = null,
        CancellationToken ct = default);

    Task<MessageResponse> RevokeSessionAsync(int userId, int sessionId, CancellationToken ct = default);
}

public interface IAdminUserService
{
    Task<AdminDashboardStatsResponse> GetDashboardStatsAsync(CancellationToken ct = default);

    Task<PagedResult<AdminUserListItemResponse>> GetUsersPagedAsync(AdminUserQuery query, CancellationToken ct = default);

    Task<AdminUserDetailResponse> GetUserDetailsAsync(int userId, CancellationToken ct = default);

    Task<AdminUserDetailResponse> CreateUserAsync(AdminCreateUserRequest request, int actingAdminId, CancellationToken ct = default);

    Task<AdminUserDetailResponse> UpdateUserRoleAsync(int userId, UserRole newRole, int actingAdminId, CancellationToken ct = default);

    Task<AdminUserDetailResponse> SuspendUserAsync(int userId, string reason, int actingAdminId, CancellationToken ct = default);

    Task<AdminUserDetailResponse> ReactivateUserAsync(int userId, int actingAdminId, CancellationToken ct = default);

    Task<MessageResponse> DeleteUserAsync(int userId, int actingAdminId, CancellationToken ct = default);
}
