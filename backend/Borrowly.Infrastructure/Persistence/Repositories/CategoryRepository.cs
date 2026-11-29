using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository
    : ICategoryRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public CategoryRepository(
        BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Category?> GetByIdAsync(int categoryId, CancellationToken ct = default) =>
        _dbContext.Categories.SingleOrDefaultAsync(category => category.CategoryId == categoryId, ct);

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default) =>
        await _dbContext.Categories.AsNoTracking().OrderBy(category => category.Name).ToListAsync(ct);
}
