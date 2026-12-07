using Borrowly.Api.Hubs;
using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Chat;
using Borrowly.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Admin))]
[Route("api/admin/chats")]
public sealed class AdminChatsController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IHubContext<ChatHub> _hubContext;

    public AdminChatsController(
        IChatService chatService,
        ICurrentUserService currentUserService,
        IHubContext<ChatHub> hubContext)
    {
        _chatService = chatService;
        _currentUserService = currentUserService;
        _hubContext = hubContext;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AdminFlaggedChatSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminFlaggedChatSummaryResponse>>> GetFlaggedChats(CancellationToken ct)
    {
        return Ok(await _chatService.GetFlaggedChatsForAdminAsync(ct));
    }

    [HttpGet("{requestId:int}")]
    [ProducesResponseType(typeof(BorrowingChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BorrowingChatResponse>> GetFlaggedChat(int requestId, CancellationToken ct)
    {
        return Ok(await _chatService.GetChatForAdminAsync(requestId, ct));
    }

    [HttpPost("{requestId:int}/block")]
    [ProducesResponseType(typeof(BorrowingChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingChatResponse>> BlockChat(
        int requestId,
        [FromBody] BlockChatRequest request,
        CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        var updated = await _chatService.BlockChatByAdminAsync(adminId, requestId, request.Reason, ct);

        await _hubContext.Clients
            .Group(ChatHub.GroupName(requestId))
            .SendAsync("ChatBlocked", updated, ct);

        return Ok(updated);
    }

    [HttpDelete("{requestId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteChat(int requestId, CancellationToken ct)
    {
        var adminId = GetRequiredAdminId();
        await _chatService.DeleteChatByAdminAsync(adminId, requestId, ct);

        await _hubContext.Clients
            .Group(ChatHub.GroupName(requestId))
            .SendAsync("ChatDeleted", new { requestId }, ct);

        return NoContent();
    }

    private int GetRequiredAdminId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException("Administrator identity claim is missing.", "UNAUTHORIZED");
    }
}
