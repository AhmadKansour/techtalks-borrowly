using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents an in-app local notification sent by the system or another user.
/// </summary>
public class Notification
{
    public int NotificationId { get; private set; }

    public int RecipientUserId { get; private set; }

    public int? SenderUserId { get; private set; }

    public NotificationType Type { get; private set; }

    public string Title { get; private set; } = null!;

    public string Message { get; private set; } = null!;

    public string? RelatedEntityType { get; private set; }

    public int? RelatedEntityId { get; private set; }

    public bool IsRead { get; private set; }

    public DateTime? ReadAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public User RecipientUser { get; private set; } = null!;

    public User? SenderUser { get; private set; }

    // Required by EF Core
    protected Notification() { }

    public Notification(
        int recipientUserId,
        NotificationType type,
        string title,
        string message,
        int? senderUserId = null,
        string? relatedEntityType = null,
        int? relatedEntityId = null)
    {
        if (recipientUserId <= 0)
            throw new ArgumentOutOfRangeException(nameof(recipientUserId), "Recipient user ID must be greater than zero.");

        if (senderUserId.HasValue && senderUserId.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(senderUserId), "Sender user ID must be greater than zero.");

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Notification title is required.", nameof(title));

        title = title.Trim();
        if (title.Length > 150)
            throw new ArgumentException("Notification title cannot exceed 150 characters.", nameof(title));

        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Notification message is required.", nameof(message));

        message = message.Trim();
        if (message.Length > 1000)
            throw new ArgumentException("Notification message cannot exceed 1000 characters.", nameof(message));

        RecipientUserId = recipientUserId;
        SenderUserId = senderUserId;
        Type = type;
        Title = title;
        Message = message;
        RelatedEntityType = string.IsNullOrWhiteSpace(relatedEntityType) ? null : relatedEntityType.Trim();
        RelatedEntityId = relatedEntityId;
        IsRead = false;
        CreatedAt = DateTime.UtcNow;
    }

    public void MarkAsRead()
    {
        if (IsRead)
            return;

        IsRead = true;
        ReadAt = DateTime.UtcNow;
    }

    public void MarkAsUnread()
    {
        IsRead = false;
        ReadAt = null;
    }
}
