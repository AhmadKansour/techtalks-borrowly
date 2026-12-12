namespace Borrowly.Domain.Entities;

public class ChatMessage
{
    public int ChatMessageId { get; private set; }

    public int RequestId { get; private set; }

    public int SenderUserId { get; private set; }

    public string Content { get; private set; } = null!;

    public DateTime SentAt { get; private set; }

    public BorrowingChat Chat { get; private set; } = null!;

    public User SenderUser { get; private set; } = null!;

    // Required by EF Core
    protected ChatMessage() { }

    public ChatMessage(int requestId, int senderUserId, string content)
    {
        if (requestId <= 0)
            throw new ArgumentOutOfRangeException(nameof(requestId));

        if (senderUserId <= 0)
            throw new ArgumentOutOfRangeException(nameof(senderUserId));

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Message content is required.", nameof(content));

        content = content.Trim();
        if (content.Length > 2000)
            throw new ArgumentException("Message cannot exceed 2000 characters.", nameof(content));

        RequestId = requestId;
        SenderUserId = senderUserId;
        Content = content;
        SentAt = DateTime.UtcNow;
    }
}
