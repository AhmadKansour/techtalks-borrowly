namespace Borrowly.Application.DTOs.Profile;

public sealed record UserProfileResponse(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsEmailVerified,
    DateTime? EmailVerifiedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string AuthProvider = "Local",
    bool HasPassword = true);

public sealed record UpdateProfileRequest(
    string FullName,
    string? PhoneNumber);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);

public sealed record ActiveSessionResponse(
    int RefreshTokenId,
    DateTime CreatedAt,
    DateTime ExpiresAt,
    string? CreatedByIp,
    string? UserAgent,
    bool IsCurrent);
