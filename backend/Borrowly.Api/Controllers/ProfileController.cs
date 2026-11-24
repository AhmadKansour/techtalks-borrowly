using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Application.DTOs.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;
    private readonly ICurrentUserService _currentUserService;

    public ProfileController(
        IProfileService profileService,
        ICurrentUserService currentUserService)
    {
        _profileService = profileService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileResponse>> GetProfile(CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _profileService.GetProfileAsync(userId, ct);
        return Ok(result);
    }

    [HttpPut]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileResponse>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _profileService.UpdateProfileAsync(userId, request, ct);
        return Ok(result);
    }

    [HttpPut("password")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _profileService.ChangePasswordAsync(userId, request, ct);
        return Ok(result);
    }

    [HttpGet("sessions")]
    [ProducesResponseType(typeof(IReadOnlyList<ActiveSessionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ActiveSessionResponse>>> GetActiveSessions(
        [FromHeader(Name = "X-Refresh-Token")] string? currentRefreshToken,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var sessions = await _profileService.GetActiveSessionsAsync(userId, currentRefreshToken, ct);
        return Ok(sessions);
    }

    [HttpDelete("sessions/{sessionId:int}")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> RevokeSession(int sessionId, CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _profileService.RevokeSessionAsync(userId, sessionId, ct);
        return Ok(result);
    }

    private int GetRequiredUserId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException("User identity claim is missing.", "UNAUTHORIZED");
    }
}
