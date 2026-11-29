using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Equipment;

namespace Borrowly.Application.Services;

public sealed class CategoryService(ICategoryRepository repository) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken ct = default)
    {
        var categories = await repository.GetAllAsync(ct);
        return categories.Select(category => new CategoryResponse(category.CategoryId, category.Name)).ToList();
    }
}
