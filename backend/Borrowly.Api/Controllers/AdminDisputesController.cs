using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Admin))]
[Route("api/admin/disputes")]
public sealed class AdminDisputesController : ControllerBase
{
    private readonly IBorrowingService _borrowingService;
    private readonly ICurrentUserService _currentUserService;

    public AdminDisputesController(
        IBorrowingService borrowingService,
        ICurrentUserService currentUserService)
    {
        _borrowingService = borrowingService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BorrowingResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BorrowingResponse>>> GetDisputes(CancellationToken ct)
    {
        var result = await _borrowingService.GetDisputedAsync(ct);
        return Ok(result);
    }

    [HttpPost("{requestId:int}/resolve")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> ResolveDispute(
        int requestId,
        [FromBody] ResolveDisputeRequest request,
        CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var result = await _borrowingService.ResolveDisputeAsync(adminId, requestId, request, ct);
        return Ok(result);
    }

    [HttpPost("{requestId:int}/finalize")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> FinalizeDispute(
        int requestId,
        CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var result = await _borrowingService.FinalizeDisputedReturnAsync(adminId, requestId, ct);
        return Ok(result);
    }

    private int GetRequiredAdminId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException("Administrator identity claim is missing.", "UNAUTHORIZED");
    }
}
