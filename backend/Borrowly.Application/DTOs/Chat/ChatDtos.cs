using System.ComponentModel.DataAnnotations;

namespace Borrowly.Application.DTOs.Chat;

public sealed class ChatMessageResponse
{
    public int ChatMessageId { get; init; }
    public int RequestId { get; init; }
    public int SenderUserId { get; init; }
    public string SenderName { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime SentAt { get; init; }
}

public sealed class BorrowingChatResponse
{
    public int RequestId { get; init; }
    public int EquipmentId { get; init; }
    public string EquipmentTitle { get; init; } = string.Empty;
    public int BorrowerId { get; init; }
    public string BorrowerName { get; init; } = string.Empty;
    public int OwnerId { get; init; }
    public string OwnerName { get; init; } = string.Empty;
    public bool IsAdminReviewRequested { get; init; }
    public int? AdminReviewRequestedByUserId { get; init; }
    public string? AdminReviewReason { get; init; }
    public DateTime? AdminReviewRequestedAt { get; init; }
    public bool IsBlocked { get; init; }
    public string? BlockReason { get; init; }
    public DateTime? BlockedAt { get; init; }
    public bool IsDeleted { get; init; }
    public IReadOnlyList<ChatMessageResponse> Messages { get; init; } = Array.Empty<ChatMessageResponse>();
}

public sealed class AdminFlaggedChatSummaryResponse
{
    public int RequestId { get; init; }
    public string EquipmentTitle { get; init; } = string.Empty;
    public string BorrowerName { get; init; } = string.Empty;
    public string OwnerName { get; init; } = string.Empty;
    public string? AdminReviewReason { get; init; }
    public DateTime? AdminReviewRequestedAt { get; init; }
    public bool IsBlocked { get; init; }
    public string? BlockReason { get; init; }
    public int MessageCount { get; init; }
}

public sealed class SendChatMessageRequest
{
    [Required]
    [MaxLength(2000)]
    public string Content { get; init; } = string.Empty;
}

public sealed class RequestChatReviewRequest
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; init; } = string.Empty;
}

public sealed class BlockChatRequest
{
    [Required]
    [MaxLength(500)]
    public string Reason { get; init; } = string.Empty;
}
