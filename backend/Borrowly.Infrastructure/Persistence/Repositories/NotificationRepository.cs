using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public NotificationRepository(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Notification?> GetByIdAsync(int notificationId, CancellationToken ct = default)
        => _dbContext.Notifications
            .Include(n => n.SenderUser)
            .SingleOrDefaultAsync(n => n.NotificationId == notificationId, ct);

    public async Task<IReadOnlyList<Notification>> GetForUserAsync(
        int recipientUserId,
        bool unreadOnly = false,
        int limit = 50,
        CancellationToken ct = default)
    {
        var safeLimit = Math.Clamp(limit, 1, 100);

        var query = _dbContext.Notifications
            .AsNoTracking()
            .Include(n => n.SenderUser)
            .Where(n => n.RecipientUserId == recipientUserId);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.NotificationId)
            .Take(safeLimit)
            .ToListAsync(ct);
    }

    public Task<int> GetUnreadCountAsync(int recipientUserId, CancellationToken ct = default)
        => _dbContext.Notifications
            .CountAsync(n => n.RecipientUserId == recipientUserId && !n.IsRead, ct);

    public async Task AddAsync(Notification notification, CancellationToken ct = default)
        => await _dbContext.Notifications.AddAsync(notification, ct);

    public async Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken ct = default)
        => await _dbContext.Notifications.AddRangeAsync(notifications, ct);

    public async Task<int> MarkAllAsReadAsync(int recipientUserId, CancellationToken ct = default)
    {
        var unread = await _dbContext.Notifications
            .Where(n => n.RecipientUserId == recipientUserId && !n.IsRead)
            .ToListAsync(ct);

        foreach (var item in unread)
        {
            item.MarkAsRead();
        }

        return unread.Count;
    }
}
