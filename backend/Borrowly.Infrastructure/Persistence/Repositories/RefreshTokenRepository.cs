using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public RefreshTokenRepository(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RefreshToken?> GetByIdAsync(int refreshTokenId, CancellationToken ct = default) =>
        _dbContext.RefreshTokens.FirstOrDefaultAsync(rt => rt.RefreshTokenId == refreshTokenId, ct);

    public Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default) =>
        _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, ct);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(int userId, CancellationToken ct = default) =>
        await _dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync(ct);

    public async Task AddAsync(RefreshToken token, CancellationToken ct = default) =>
        await _dbContext.RefreshTokens.AddAsync(token, ct);
}
