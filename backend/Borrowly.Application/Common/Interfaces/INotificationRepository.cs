using Borrowly.Domain.Entities;

namespace Borrowly.Application.Common.Interfaces;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(int notificationId, CancellationToken ct = default);

    Task<IReadOnlyList<Notification>> GetForUserAsync(
        int recipientUserId,
        bool unreadOnly = false,
        int limit = 50,
        CancellationToken ct = default);

    Task<int> GetUnreadCountAsync(int recipientUserId, CancellationToken ct = default);

    Task AddAsync(Notification notification, CancellationToken ct = default);

    Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken ct = default);

    Task<int> MarkAllAsReadAsync(int recipientUserId, CancellationToken ct = default);
}
