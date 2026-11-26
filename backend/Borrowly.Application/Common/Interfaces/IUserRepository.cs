using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Common.Interfaces;

public sealed record AdminUserStats(
    int TotalUsers,
    int ActiveUsers,
    int SuspendedUsers,
    int AdminCount,
    int StudentCount,
    int UnverifiedUsers);

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int userId, CancellationToken ct = default);

    Task<User?> GetActiveByIdAsync(int userId, CancellationToken ct = default);

    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default);

    Task<User?> GetByExternalProviderAsync(
        AuthProvider provider,
        string externalProviderId,
        CancellationToken ct = default);

    Task<bool> ExistsByEmailAsync(string normalizedEmail, int? excludeUserId = null, CancellationToken ct = default);

    Task<bool> ExistsByPhoneAsync(string normalizedPhone, int? excludeUserId = null, CancellationToken ct = default);

    Task<int> CountActiveAdminsAsync(CancellationToken ct = default);

    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPagedUsersAsync(
        string? search,
        UserRole? role,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<AdminUserStats> GetUserStatsAsync(CancellationToken ct = default);

    Task AddAsync(User user, CancellationToken ct = default);
}
