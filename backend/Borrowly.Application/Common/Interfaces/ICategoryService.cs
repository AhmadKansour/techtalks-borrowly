using Borrowly.Application.DTOs.Equipment;

namespace Borrowly.Application.Common.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken ct = default);
}
