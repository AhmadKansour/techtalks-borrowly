using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Infrastructure.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Borrowly.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IEmailVerificationService _emailVerificationService;
    private readonly IPasswordResetService _passwordResetService;
    private readonly ICurrentUserService _currentUserService;
    private readonly GoogleAuthOptions _googleOptions;

    public AuthController(
        IAuthService authService,
        IEmailVerificationService emailVerificationService,
        IPasswordResetService passwordResetService,
        ICurrentUserService currentUserService,
        IOptions<GoogleAuthOptions> googleOptions)
    {
        _authService = authService;
        _emailVerificationService = emailVerificationService;
        _passwordResetService = passwordResetService;
        _currentUserService = currentUserService;
        _googleOptions = googleOptions.Value;
    }

    [HttpGet("providers")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthProvidersResponse), StatusCodes.Status200OK)]
    public ActionResult<AuthProvidersResponse> GetProviders()
    {
        var configured = !string.IsNullOrWhiteSpace(_googleOptions.ClientId) &&
            !_googleOptions.ClientId.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase);

        return Ok(new AuthProvidersResponse(
            configured,
            configured ? _googleOptions.ClientId : null));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken ct)
    {
        var result = await _authService.RegisterAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken ct)
    {
        var result = await _emailVerificationService.VerifyEmailAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken ct)
    {
        var result = await _emailVerificationService.ResendVerificationCodeAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();
        var result = await _authService.LoginAsync(request, ipAddress, userAgent, ct);
        return Ok(result);
    }

    [HttpPost("google")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> LoginWithGoogle(
        [FromBody] GoogleLoginRequest request,
        CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();
        var result = await _authService.LoginWithGoogleAsync(request, ipAddress, userAgent, ct);
        return Ok(result);
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken ct)
    {
        var result = await _passwordResetService.ForgotPasswordAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("verify-reset-code")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> VerifyResetCode(
        [FromBody] VerifyResetCodeRequest request,
        CancellationToken ct)
    {
        var result = await _passwordResetService.VerifyResetCodeAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthSensitivePolicy")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken ct)
    {
        var result = await _passwordResetService.ResetPasswordAsync(request, ct);
        return Ok(result);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();
        var result = await _authService.RefreshTokenAsync(request.RefreshToken, ipAddress, userAgent, ct);
        return Ok(result);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Logout(
        [FromBody] LogoutRequest? request,
        CancellationToken ct)
    {
        await _authService.LogoutAsync(_currentUserService.UserId, request?.RefreshToken, ct);
        return Ok(new MessageResponse("Logged out successfully."));
    }

    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> LogoutAll(CancellationToken ct)
    {
        var userId = _currentUserService.UserId
            ?? throw new AuthenticationFailedException("User identity claim is missing.", "UNAUTHORIZED");

        var result = await _authService.LogoutAllAsync(userId, ct);
        return Ok(result);
    }
}
