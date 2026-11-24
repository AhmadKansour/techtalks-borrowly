namespace Borrowly.Application.DTOs.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string PhoneNumber,
    string Password,
    string ConfirmPassword);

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

public sealed record RefreshTokenRequest(
    string RefreshToken);

public sealed record LogoutRequest(
    string? RefreshToken = null);

public sealed record AuthUserDto(
    int UserId,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role,
    bool IsEmailVerified);

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    AuthUserDto User);

public sealed record MessageResponse(
    string Message);
