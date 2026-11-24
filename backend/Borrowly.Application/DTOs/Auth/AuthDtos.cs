namespace Borrowly.Application.DTOs.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string PhoneNumber,
    string Password,
    string ConfirmPassword,
    string? Website = null);

public sealed record RegisterResponse(
    int UserId,
    string Email,
    string FullName,
    bool RequiresEmailVerification,
    string Message);

public sealed record VerifyEmailRequest(
    string Email,
    string Code);

public sealed record ResendVerificationRequest(
    string Email);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record GoogleLoginRequest(
    string IdToken);

public sealed record AuthProvidersResponse(
    bool GoogleEnabled,
    string? GoogleClientId);

public sealed record ForgotPasswordRequest(
    string Email);

public sealed record VerifyResetCodeRequest(
    string Email,
    string Code);

public sealed record ResetPasswordRequest(
    string Email,
    string Code,
    string NewPassword,
    string ConfirmPassword);

public sealed record RefreshTokenRequest(
    string RefreshToken);

public sealed record LogoutRequest(
    string? RefreshToken = null);

public sealed record AuthUserDto(
    int UserId,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsEmailVerified,
    string AuthProvider = "Local",
    bool HasPassword = true);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    AuthUserDto User);

public sealed record MessageResponse(
    string Message);
