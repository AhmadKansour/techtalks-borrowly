using Borrowly.Domain.Entities;

namespace Borrowly.Application.Common.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByIdAsync(int refreshTokenId, CancellationToken ct = default);

    Task<RefreshToken?> GetByTokenHashWithUserAsync(string tokenHash, CancellationToken ct = default);

    Task<IReadOnlyList<RefreshToken>> GetActiveByUserIdAsync(int userId, CancellationToken ct = default);

    Task AddAsync(RefreshToken token, CancellationToken ct = default);
}
