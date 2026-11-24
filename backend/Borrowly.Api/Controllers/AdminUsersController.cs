using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Common.Models;
using Borrowly.Application.DTOs.Admin;
using Borrowly.Application.DTOs.Auth;
using Borrowly.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Admin))]
[Route("api/admin")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUserService;
    private readonly ICurrentUserService _currentUserService;

    public AdminUsersController(
        IAdminUserService adminUserService,
        ICurrentUserService currentUserService)
    {
        _adminUserService = adminUserService;
        _currentUserService = currentUserService;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(AdminDashboardStatsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminDashboardStatsResponse>> GetDashboardStats(CancellationToken ct)
    {
        var stats = await _adminUserService.GetDashboardStatsAsync(ct);
        return Ok(stats);
    }

    [HttpGet("users")]
    [ProducesResponseType(typeof(PagedResult<AdminUserListItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AdminUserListItemResponse>>> GetUsers(
        [FromQuery] string? search,
        [FromQuery] UserRole? role,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var query = new AdminUserQuery(search, role, status, page, pageSize);
        var result = await _adminUserService.GetUsersPagedAsync(query, ct);
        return Ok(result);
    }

    [HttpGet("users/{id:int}")]
    [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserDetailResponse>> GetUserById(int id, CancellationToken ct)
    {
        var result = await _adminUserService.GetUserDetailsAsync(id, ct);
        return Ok(result);
    }

    [HttpPost("users")]
    [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AdminUserDetailResponse>> CreateUser(
        [FromBody] AdminCreateUserRequest request,
        CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var created = await _adminUserService.CreateUserAsync(request, adminId, ct);
        return CreatedAtAction(nameof(GetUserById), new { id = created.UserId }, created);
    }

    [HttpPut("users/{id:int}/role")]
    [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserDetailResponse>> UpdateUserRole(
        int id,
        [FromBody] AdminUpdateRoleRequest request,
        CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var updated = await _adminUserService.UpdateUserRoleAsync(id, request.Role, adminId, ct);
        return Ok(updated);
    }

    [HttpPost("users/{id:int}/suspend")]
    [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserDetailResponse>> SuspendUser(
        int id,
        [FromBody] AdminSuspendUserRequest request,
        CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var updated = await _adminUserService.SuspendUserAsync(id, request.Reason, adminId, ct);
        return Ok(updated);
    }

    [HttpPost("users/{id:int}/reactivate")]
    [ProducesResponseType(typeof(AdminUserDetailResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminUserDetailResponse>> ReactivateUser(int id, CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var updated = await _adminUserService.ReactivateUserAsync(id, adminId, ct);
        return Ok(updated);
    }

    [HttpDelete("users/{id:int}")]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> DeleteUser(int id, CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var result = await _adminUserService.DeleteUserAsync(id, adminId, ct);
        return Ok(result);
    }

    private int GetRequiredAdminId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException("Administrator identity claim is missing.", "UNAUTHORIZED");
    }
}
