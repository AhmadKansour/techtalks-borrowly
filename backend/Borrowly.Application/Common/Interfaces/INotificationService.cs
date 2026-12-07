using Borrowly.Application.DTOs.Notifications;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Common.Interfaces;

public interface INotificationService
{
    Task<NotificationListResponse> GetMyNotificationsAsync(
        int userId,
        bool unreadOnly = false,
        int limit = 50,
        CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default);

    Task<NotificationResponse> MarkAsReadAsync(
        int userId,
        int notificationId,
        CancellationToken ct = default);

    Task<int> MarkAllAsReadAsync(int userId, CancellationToken ct = default);

    Task<NotificationResponse> SendNotificationAsync(
        int senderUserId,
        SendNotificationRequest request,
        CancellationToken ct = default);

    Task<int> SendBroadcastAsync(
        int adminUserId,
        BroadcastNotificationRequest request,
        CancellationToken ct = default);

    Task<IReadOnlyList<NotificationRecipientResponse>> GetRecipientDirectoryAsync(
        int currentUserId,
        string? search = null,
        CancellationToken ct = default);

    Task NotifySystemAsync(
        int recipientUserId,
        NotificationType type,
        string title,
        string message,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        int? senderUserId = null,
        CancellationToken ct = default);
}
