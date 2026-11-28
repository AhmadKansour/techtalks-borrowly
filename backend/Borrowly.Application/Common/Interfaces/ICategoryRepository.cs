using Borrowly.Domain.Entities;

namespace Borrowly.Application.Common.Interfaces;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int categoryId, CancellationToken ct = default);

    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default);
}
