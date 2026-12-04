using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Borrowing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/v1/borrowing-requests")]
public sealed class BorrowingController : ControllerBase
{
    private readonly IBorrowingService _borrowingService;
    private readonly ICurrentUserService _currentUserService;

    public BorrowingController(
        IBorrowingService borrowingService,
        ICurrentUserService currentUserService)
    {
        _borrowingService = borrowingService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> CreateBorrowingRequest(
        [FromBody] CreateBorrowingRequest request,
        CancellationToken ct)
    {
        var borrowerId = GetRequiredUserId();

        var result = await _borrowingService
            .CreateAsync(borrowerId, request, ct);

        return Created(
    $"/api/v1/borrowing-requests/{result.RequestId}",
    result);
    }

    [HttpGet("outgoing")]
    [ProducesResponseType(typeof(IReadOnlyList<BorrowingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<BorrowingResponse>>> GetOutgoingBorrowingRequests(
        CancellationToken ct)
    {
        var borrowerId = GetRequiredUserId();

        var result = await _borrowingService
            .GetOutgoingAsync(borrowerId, ct);

        return Ok(result);
    }

    [HttpGet("incoming")]
    [ProducesResponseType(typeof(IReadOnlyList<BorrowingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<BorrowingResponse>>> GetIncomingBorrowingRequests(
        CancellationToken ct)
    {
        var ownerId = GetRequiredUserId();

        var result = await _borrowingService
            .GetIncomingAsync(ownerId, ct);

        return Ok(result);
    }

    [HttpPost("{id:int}/approve")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> ApproveBorrowingRequest(
        int id,
        [FromBody] ApproveBorrowingRequest request,
        CancellationToken ct)
    {
        var ownerId = GetRequiredUserId();

        var result = await _borrowingService
            .ApproveAsync(ownerId, id, request, ct);

        return Ok(result);
    }

    [HttpPost("{id:int}/reject")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> RejectBorrowingRequest(
        int id,
        CancellationToken ct)
    {
        var ownerId = GetRequiredUserId();

        var result = await _borrowingService
            .RejectAsync(ownerId, id, ct);

        return Ok(result);
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> CancelBorrowingRequest(
        int id,
        CancellationToken ct)
    {
        var borrowerId = GetRequiredUserId();

        var result = await _borrowingService
            .CancelAsync(borrowerId, id, ct);

        return Ok(result);
    }

    [HttpPost("{id:int}/handover/confirm")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> ConfirmHandover(
        int id,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _borrowingService.ConfirmHandoverAsync(userId, id, ct);
        return Ok(result);
    }

    [HttpPost("{id:int}/return/confirm")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> ConfirmReturn(
        int id,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _borrowingService.ConfirmReturnAsync(userId, id, ct);
        return Ok(result);
    }

    [HttpPost("{id:int}/dispute")]
    [ProducesResponseType(typeof(BorrowingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingResponse>> OpenDispute(
        int id,
        [FromBody] OpenDisputeRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var result = await _borrowingService.OpenDisputeAsync(userId, id, request, ct);
        return Ok(result);
    }

    private int GetRequiredUserId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException(
                "User identity claim is missing.",
                "UNAUTHORIZED");
    }
}