using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public UserRepository(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByIdAsync(int userId, CancellationToken ct = default) =>
        _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct);

    public Task<User?> GetActiveByIdAsync(int userId, CancellationToken ct = default) =>
        _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId && !u.IsDeleted, ct);

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) =>
        _dbContext.Users.FirstOrDefaultAsync(
            u => u.Email == normalizedEmail && !u.IsDeleted,
            ct);

    public Task<User?> GetByExternalProviderAsync(
        AuthProvider provider,
        string externalProviderId,
        CancellationToken ct = default) =>
        _dbContext.Users.FirstOrDefaultAsync(
            u => u.AuthProvider == provider && u.ExternalProviderId == externalProviderId && !u.IsDeleted,
            ct);

    public Task<bool> ExistsByEmailAsync(
        string normalizedEmail,
        int? excludeUserId = null,
        CancellationToken ct = default) =>
        _dbContext.Users.AnyAsync(
            u => u.Email == normalizedEmail &&
                 (!excludeUserId.HasValue || u.UserId != excludeUserId.Value),
            ct);

    public Task<bool> ExistsByPhoneAsync(
        string normalizedPhone,
        int? excludeUserId = null,
        CancellationToken ct = default) =>
        _dbContext.Users.AnyAsync(
            u => u.PhoneNumber == normalizedPhone &&
                 (!excludeUserId.HasValue || u.UserId != excludeUserId.Value),
            ct);

    public Task<int> CountActiveAdminsAsync(CancellationToken ct = default) =>
        _dbContext.Users.CountAsync(
            u => u.Role == UserRole.Admin && !u.IsDeleted && !u.IsSuspended,
            ct);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedUsersAsync(
        string? search,
        UserRole? role,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        IQueryable<User> query = _dbContext.Users
            .AsNoTracking()
            .Where(u => !u.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(term)));
        }

        if (role.HasValue)
        {
            query = query.Where(u => u.Role == role.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            switch (status.Trim().ToLowerInvariant())
            {
                case "active":
                    query = query.Where(u => !u.IsSuspended && u.IsEmailVerified);
                    break;
                case "suspended":
                    query = query.Where(u => u.IsSuspended);
                    break;
                case "unverified":
                    query = query.Where(u => !u.IsEmailVerified);
                    break;
                case "locked":
                    var now = DateTime.UtcNow;
                    query = query.Where(u => u.LockoutEnd != null && u.LockoutEnd > now);
                    break;
            }
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.UserId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<AdminUserStats> GetUserStatsAsync(CancellationToken ct = default)
    {
        var summary = await _dbContext.Users
            .AsNoTracking()
            .Where(u => !u.IsDeleted)
            .GroupBy(_ => 1)
            .Select(g => new AdminUserStats(
                g.Count(),
                g.Count(u => !u.IsSuspended && u.IsEmailVerified),
                g.Count(u => u.IsSuspended),
                g.Count(u => u.Role == UserRole.Admin),
                g.Count(u => u.Role == UserRole.Student),
                g.Count(u => !u.IsEmailVerified)))
            .FirstOrDefaultAsync(ct);

        return summary ?? new AdminUserStats(0, 0, 0, 0, 0, 0);
    }

    public async Task AddAsync(User user, CancellationToken ct = default) =>
        await _dbContext.Users.AddAsync(user, ct);
}
