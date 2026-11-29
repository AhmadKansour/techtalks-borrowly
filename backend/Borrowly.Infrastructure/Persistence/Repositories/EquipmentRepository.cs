using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Borrowly.Domain.Enums;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class EquipmentRepository
    : IEquipmentRepository
{
    private readonly BorrowlyDbContext _dbContext;

    public EquipmentRepository(
        BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Equipment>>
        GetByOwnerIdAsync(
            int ownerId,
            CancellationToken ct = default)
    {
        return await WithDetails(VisibleListings().AsNoTracking())
            .Where(e =>
                e.OwnerId == ownerId)
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.EquipmentId)
            .ToListAsync(ct);
    }
    public Task<Equipment?> GetVisibleByIdAsync(int id, CancellationToken ct = default) =>
        WithDetails(VisibleListings().AsNoTracking()).SingleOrDefaultAsync(e => e.EquipmentId == id, ct);

    public Task<Equipment?> GetForMutationAsync(int id, CancellationToken ct = default) =>
        WithDetails(VisibleListings()).SingleOrDefaultAsync(e => e.EquipmentId == id, ct);

    public Task<bool> HasActiveBorrowingAsync(int id, CancellationToken ct = default) =>
        _dbContext.BorrowingRequests.AnyAsync(request => request.EquipmentId == id &&
            (request.Status == BorrowingStatus.Approved || request.Status == BorrowingStatus.HandedOver), ct);

    private IQueryable<Equipment> VisibleListings() =>
        _dbContext.Equipments.Where(e => !e.IsRemoved && !e.Owner.IsSuspended && !e.Owner.IsDeleted);

    private static IQueryable<Equipment> WithDetails(IQueryable<Equipment> query) =>
        query.Include(e => e.Category).Include(e => e.Images);

    public async Task AddAsync(
    Equipment equipment,
    CancellationToken ct = default)
    {
        await _dbContext.Equipments.AddAsync(
            equipment, ct);
    }

    public async Task<(
    IReadOnlyList<Equipment> Items,
    int TotalCount)> GetPagedAsync(
        int currentUserId,
        string? search,
        int? categoryId,
        AvailabilityStatus? availabilityStatus,
        string sortBy,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = VisibleListings().AsNoTracking().Where(e => e.OwnerId != currentUserId);

        // Search
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(e =>
                e.Title.Contains(search) ||
                e.Description.Contains(search));
        }

        // Category filter
        if (categoryId.HasValue)
        {
            query = query.Where(e =>
                e.CategoryId == categoryId.Value);
        }

        // Availability filter
        if (availabilityStatus.HasValue)
        {
            query = query.Where(e =>
                e.AvailabilityStatus ==
                availabilityStatus.Value);
        }

        // Count before pagination
        var totalCount = await query.CountAsync(ct);

        // Sorting
        query = sortBy.ToLowerInvariant() switch
        {
            "oldest" => query
                .OrderBy(e => e.CreatedAt)
                .ThenBy(e => e.EquipmentId),

            "title" => query
                .OrderBy(e => e.Title)
                .ThenBy(e => e.EquipmentId),

            _ => query
                .OrderByDescending(e => e.CreatedAt)
                .ThenByDescending(e => e.EquipmentId)
        };

        // Pagination
        var items = await WithDetails(query)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }
}