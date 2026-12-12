using Borrowly.Api.Hubs;
using Borrowly.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Chat;
using Borrowly.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Student))]
[Route("api/v1/borrowing-requests/{requestId:int}/chat")]
public sealed class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatController(
        IChatService chatService,
        ICurrentUserService currentUserService,
        IHubContext<ChatHub> hubContext)
    {
        _chatService = chatService;
        _currentUserService = currentUserService;
        _hubContext = hubContext;
    }

    [HttpGet]
    [ProducesResponseType(typeof(BorrowingChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BorrowingChatResponse>> GetChat(int requestId, CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        return Ok(await _chatService.GetChatForParticipantAsync(userId, requestId, ct));
    }

    [HttpPost("messages")]
    [ProducesResponseType(typeof(ChatMessageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ChatMessageResponse>> SendMessage(
        int requestId,
        [FromBody] SendChatMessageRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var limiter = HttpContext.RequestServices
            .GetRequiredService<MessagingRateLimiter>();

        if (!limiter.TryAcquire(userId, "chat"))
            return StatusCode(429, new
            {
                code = "RATE_LIMITED",
                message = "Too many messages. Please try again shortly."
            });

        var message = await _chatService.SendMessageAsync(userId, requestId, request.Content, ct);

        await _hubContext.Clients
            .Group(ChatHub.GroupName(requestId))
            .SendAsync("ReceiveMessage", message, ct);

        return Created($"/api/v1/borrowing-requests/{requestId}/chat", message);
    }

    [HttpPost("report")]
    [ProducesResponseType(typeof(BorrowingChatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BorrowingChatResponse>> RequestAdminReview(
        int requestId,
        [FromBody] RequestChatReviewRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var limiter = HttpContext.RequestServices
            .GetRequiredService<MessagingRateLimiter>();

        if (!limiter.TryAcquire(userId, "review"))
            return StatusCode(429, new
            {
                code = "RATE_LIMITED",
                message = "Too many review requests. Please try again shortly."
            });

        var updated = await _chatService.RequestAdminReviewAsync(userId, requestId, request.Reason, ct);

        await _hubContext.Clients
            .Group(ChatHub.GroupName(requestId))
            .SendAsync("ChatReviewRequested", updated, ct);

        return Ok(updated);
    }

    private int GetRequiredUserId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException(
                "User identity claim is missing.",
                "UNAUTHORIZED");
    }
}
