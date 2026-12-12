using Borrowly.Domain.Entities;

namespace Borrowly.Application.Common.Interfaces;

public interface IChatRepository
{
    Task<BorrowingChat?> GetByRequestIdAsync(int requestId, bool includeMessages = true, CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingChat>> GetFlaggedForAdminAsync(CancellationToken ct = default);

    Task AddChatAsync(BorrowingChat chat, CancellationToken ct = default);

    Task AddMessageAsync(ChatMessage message, CancellationToken ct = default);

    Task DeleteMessagesByRequestIdAsync(int requestId, CancellationToken ct = default);
}
