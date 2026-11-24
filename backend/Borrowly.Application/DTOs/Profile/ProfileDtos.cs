namespace Borrowly.Application.DTOs.Profile;

public sealed record UserProfileResponse(
    int UserId,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role,
    bool IsEmailVerified,
    DateTime? EmailVerifiedAt,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record UpdateProfileRequest(
    string FullName,
    string PhoneNumber);

public sealed record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmNewPassword);
