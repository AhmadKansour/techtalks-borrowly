using System.Security.Claims;
using Borrowly.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Borrowly.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Borrowly.Api.Hubs;

[Authorize]
public sealed class ChatHub : AuthenticatedHub
{
    private readonly IChatService _chatService;

    public ChatHub(IChatService chatService)
    {
        _chatService = chatService;
    }

    public static string GroupName(int requestId) => $"borrowing-chat-{requestId}";

    public async Task JoinBorrowingChat(int requestId)
    {
        var userId = GetRequiredUserId();
        var isAdmin = Context.User?.IsInRole("Admin") == true;

        var allowed = await _chatService.CanUserJoinChatAsync(
            userId, isAdmin, requestId, Context.ConnectionAborted);

        if (!allowed)
        {
            throw new HubException("You do not have permission to join this chat.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(requestId), Context.ConnectionAborted);
    }

    public async Task LeaveBorrowingChat(int requestId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(requestId), Context.ConnectionAborted);
    }

    public async Task SendMessage(int requestId, string content)
    {
        var userId = GetRequiredUserId();
        var limiter = Context.GetHttpContext()!.RequestServices
            .GetRequiredService<MessagingRateLimiter>();

        if (!limiter.TryAcquire(userId, "chat"))
            throw new HubException("RATE_LIMITED: Too many messages. Please try again shortly.");

        var message = await _chatService.SendMessageAsync(userId, requestId, content, Context.ConnectionAborted);
        await Clients.Group(GroupName(requestId)).SendAsync("ReceiveMessage", message, Context.ConnectionAborted);
    }

    private int GetRequiredUserId()
    {
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(raw, out var userId))
        {
            throw new HubException("User identity claim is missing.");
        }

        return userId;
    }
}
