using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Common.Interfaces;

public interface IEquipmentRepository
{
    Task<IReadOnlyList<Equipment>> GetByOwnerIdAsync(
        int ownerId,
        CancellationToken ct = default);

    Task<Equipment?> GetVisibleByIdAsync(int id, CancellationToken ct = default);

    Task<Equipment?> GetForMutationAsync(int id, CancellationToken ct = default);

    Task<bool> HasActiveBorrowingAsync(int id, CancellationToken ct = default);

    Task AddAsync(
        Equipment equipment,
        CancellationToken ct = default);

    Task<(IReadOnlyList<Equipment> Items, int TotalCount)>
        GetPagedAsync(
            int currentUserId,
            string? search,
            int? categoryId,
            AvailabilityStatus? availabilityStatus,
            string sortBy,
            int page,
            int pageSize,
            CancellationToken ct = default);
}