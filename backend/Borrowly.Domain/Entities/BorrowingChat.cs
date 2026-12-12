namespace Borrowly.Domain.Entities;

/// <summary>
/// Tracks moderation and lifecycle state for a borrowing request's direct chat.
/// Administrators can only view or moderate a chat after a participant requests review.
/// </summary>
public class BorrowingChat
{
    public int RequestId { get; private set; }

    public bool IsAdminReviewRequested { get; private set; }

    public int? AdminReviewRequestedByUserId { get; private set; }

    public string? AdminReviewReason { get; private set; }

    public DateTime? AdminReviewRequestedAt { get; private set; }

    public bool IsBlocked { get; private set; }

    public int? BlockedByAdminId { get; private set; }

    public string? BlockReason { get; private set; }

    public DateTime? BlockedAt { get; private set; }

    public bool IsDeleted { get; private set; }

    public int? DeletedByAdminId { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public BorrowingRequest BorrowingRequest { get; private set; } = null!;

    public ICollection<ChatMessage> Messages { get; private set; } = new List<ChatMessage>();

    // Required by EF Core
    protected BorrowingChat() { }

    public BorrowingChat(int requestId)
    {
        if (requestId <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestId), "Request ID must be greater than zero.");

        RequestId = requestId;
        CreatedAt = DateTime.UtcNow;
    }

    public void RequestAdminReview(int userId, string reason)
    {
        if (IsDeleted)
            throw new InvalidOperationException("Cannot request review for a deleted chat.");

        if (userId <= 0)
            throw new ArgumentOutOfRangeException(nameof(userId));

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A review reason is required.", nameof(reason));

        reason = reason.Trim();
        if (reason.Length > 500)
            throw new ArgumentException("Review reason cannot exceed 500 characters.", nameof(reason));

        IsAdminReviewRequested = true;
        AdminReviewRequestedByUserId = userId;
        AdminReviewReason = reason;
        AdminReviewRequestedAt = DateTime.UtcNow;
    }

    public void Block(int adminId, string reason)
    {
        if (!IsAdminReviewRequested)
            throw new InvalidOperationException("Chat can only be blocked after a participant requests admin review.");

        if (IsDeleted)
            throw new InvalidOperationException("Deleted chat cannot be blocked.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A block reason is required.", nameof(reason));

        reason = reason.Trim();
        if (reason.Length > 500)
            throw new ArgumentException("Block reason cannot exceed 500 characters.", nameof(reason));

        IsBlocked = true;
        BlockedByAdminId = adminId;
        BlockReason = reason;
        BlockedAt = DateTime.UtcNow;
    }

    public void MarkDeleted(int adminId)
    {
        if (!IsAdminReviewRequested)
            throw new InvalidOperationException("Chat can only be deleted after a participant requests admin review.");

        IsBlocked = true;
        IsDeleted = true;
        DeletedByAdminId = adminId;
        DeletedAt = DateTime.UtcNow;
    }
}
