using Borrowly.Application.Common.Exceptions;
using Borrowly.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Notifications;
using Borrowly.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUserService _currentUserService;

    public NotificationsController(
        INotificationService notificationService,
        ICurrentUserService currentUserService)
    {
        _notificationService = notificationService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(NotificationListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationListResponse>> GetMyNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var userId = GetRequiredUserId();
        return Ok(await _notificationService.GetMyNotificationsAsync(userId, unreadOnly, limit, ct));
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(NotificationUnreadCountResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<NotificationUnreadCountResponse>> GetUnreadCount(CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var count = await _notificationService.GetUnreadCountAsync(userId, ct);
        return Ok(new NotificationUnreadCountResponse { UnreadCount = count });
    }

    [HttpGet("recipients")]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationRecipientResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationRecipientResponse>>> GetRecipients(
        [FromQuery] string? search = null,
        CancellationToken ct = default)
    {
        var userId = GetRequiredUserId();
        return Ok(await _notificationService.GetRecipientDirectoryAsync(userId, search, ct));
    }

    [HttpPost]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationResponse>> SendNotification(
        [FromBody] SendNotificationRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var limiter = HttpContext.RequestServices
            .GetRequiredService<MessagingRateLimiter>();

        if (!limiter.TryAcquire(userId, "notification"))
            return StatusCode(429, new
            {
                code = "RATE_LIMITED",
                message = "Too many notifications. Please try again shortly."
            });

        var created = await _notificationService.SendNotificationAsync(userId, request, ct);
        return Created($"/api/v1/notifications/{created.NotificationId}", created);
    }

    [HttpPost("broadcast")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> BroadcastNotification(
        [FromBody] BroadcastNotificationRequest request,
        CancellationToken ct)
    {
        var adminId = GetRequiredUserId();
        var limiter = HttpContext.RequestServices
            .GetRequiredService<MessagingRateLimiter>();

        if (!limiter.TryAcquire(adminId, "broadcast"))
            return StatusCode(429, new
            {
                code = "RATE_LIMITED",
                message = "Too many broadcasts. Please try again shortly."
            });

        var deliveredCount = await _notificationService.SendBroadcastAsync(adminId, request, ct);
        return Ok(new { deliveredCount });
    }

    [HttpPost("{id:int}/read")]
    [ProducesResponseType(typeof(NotificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationResponse>> MarkAsRead(int id, CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        return Ok(await _notificationService.MarkAsReadAsync(userId, id, ct));
    }

    [HttpPost("read-all")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        var userId = GetRequiredUserId();
        var markedCount = await _notificationService.MarkAllAsReadAsync(userId, ct);
        return Ok(new { markedCount });
    }

    private int GetRequiredUserId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException(
                "User identity claim is missing.",
                "UNAUTHORIZED");
    }
}
