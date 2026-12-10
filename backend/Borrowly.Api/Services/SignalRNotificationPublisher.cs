using System.Globalization;
using Borrowly.Api.Hubs;
using Borrowly.Application.Common.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Borrowly.Api.Services;

public sealed class SignalRNotificationPublisher
    : INotificationPublisher
{
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<SignalRNotificationPublisher> _logger;

    public SignalRNotificationPublisher(
        IHubContext<NotificationHub> hubContext,
        ILogger<SignalRNotificationPublisher> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task PublishAsync(
        int recipientUserId,
        CancellationToken ct = default)
    {
        try
        {
            await _hubContext.Clients
                .User(recipientUserId.ToString(
                    CultureInfo.InvariantCulture))
                .SendAsync("NotificationsChanged", ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Unable to publish notification update for user {UserId}.",
                recipientUserId);
        }
    }
}
