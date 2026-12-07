using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class ChatRepository : IChatRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public ChatRepository(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BorrowingChat?> GetByRequestIdAsync(
        int requestId,
        bool includeMessages = true,
        CancellationToken ct = default)
    {
        var query = _dbContext.BorrowingChats
            .Include(c => c.BorrowingRequest).ThenInclude(r => r.Equipment).ThenInclude(e => e.Owner)
            .Include(c => c.BorrowingRequest).ThenInclude(r => r.Borrower)
            .AsQueryable();

        if (includeMessages)
        {
            query = query
                .Include(c => c.Messages)
                .ThenInclude(m => m.SenderUser);
        }

        return await query.SingleOrDefaultAsync(c => c.RequestId == requestId, ct);
    }

    public async Task<IReadOnlyList<BorrowingChat>> GetFlaggedForAdminAsync(CancellationToken ct = default)
        => await _dbContext.BorrowingChats
            .AsNoTracking()
            .Include(c => c.BorrowingRequest).ThenInclude(r => r.Equipment).ThenInclude(e => e.Owner)
            .Include(c => c.BorrowingRequest).ThenInclude(r => r.Borrower)
            .Include(c => c.Messages)
            .Where(c => c.IsAdminReviewRequested && !c.IsDeleted)
            .OrderByDescending(c => c.AdminReviewRequestedAt)
            .ToListAsync(ct);

    public async Task AddChatAsync(BorrowingChat chat, CancellationToken ct = default)
        => await _dbContext.BorrowingChats.AddAsync(chat, ct);

    public async Task AddMessageAsync(ChatMessage message, CancellationToken ct = default)
        => await _dbContext.ChatMessages.AddAsync(message, ct);

    public async Task DeleteMessagesByRequestIdAsync(int requestId, CancellationToken ct = default)
    {
        var messages = await _dbContext.ChatMessages
            .Where(m => m.RequestId == requestId)
            .ToListAsync(ct);

        if (messages.Count > 0)
        {
            _dbContext.ChatMessages.RemoveRange(messages);
        }
    }
}
