using System.ComponentModel.DataAnnotations;

namespace Borrowly.Application.DTOs.Notifications;

public sealed class NotificationResponse
{
    public int NotificationId { get; init; }
    public int RecipientUserId { get; init; }
    public int? SenderUserId { get; init; }
    public string SenderName { get; init; } = "Borrowly System";
    public string Type { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? RelatedEntityType { get; init; }
    public int? RelatedEntityId { get; init; }
    public bool IsRead { get; init; }
    public DateTime? ReadAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class NotificationListResponse
{
    public IReadOnlyList<NotificationResponse> Items { get; init; } = Array.Empty<NotificationResponse>();
    public int UnreadCount { get; init; }
}

public sealed class NotificationUnreadCountResponse
{
    public int UnreadCount { get; init; }
}

public sealed class NotificationRecipientResponse
{
    public int UserId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
}

public sealed class SendNotificationRequest
{
    public int? RecipientUserId { get; init; }

    [EmailAddress]
    public string? RecipientEmail { get; init; }

    [Required]
    [MaxLength(150)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Message { get; init; } = string.Empty;

    [MaxLength(60)]
    public string? RelatedEntityType { get; init; }

    public int? RelatedEntityId { get; init; }
}

public sealed class BroadcastNotificationRequest
{
    [Required]
    [MaxLength(150)]
    public string Title { get; init; } = string.Empty;

    [Required]
    [MaxLength(1000)]
    public string Message { get; init; } = string.Empty;
}
