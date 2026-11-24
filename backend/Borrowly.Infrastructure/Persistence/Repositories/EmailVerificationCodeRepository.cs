using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class EmailVerificationCodeRepository : IEmailVerificationCodeRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public EmailVerificationCodeRepository(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<EmailVerificationCode?> GetLatestActiveCodeAsync(
        int userId,
        VerificationPurpose purpose,
        CancellationToken ct = default) =>
        _dbContext.EmailVerificationCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose && !c.IsUsed)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<EmailVerificationCode>> GetActiveCodesAsync(
        int userId,
        VerificationPurpose purpose,
        CancellationToken ct = default) =>
        await _dbContext.EmailVerificationCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose && !c.IsUsed)
            .ToListAsync(ct);

    public Task<EmailVerificationCode?> GetLatestCodeCreatedAfterAsync(
        int userId,
        VerificationPurpose purpose,
        DateTime afterUtc,
        CancellationToken ct = default) =>
        _dbContext.EmailVerificationCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose && c.CreatedAt >= afterUtc)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(EmailVerificationCode code, CancellationToken ct = default) =>
        await _dbContext.EmailVerificationCodes.AddAsync(code, ct);
}
