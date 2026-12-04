using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence.Repositories;

public sealed class BorrowingRepository : IBorrowingRepository
{
    // SQL Server error numbers for unique index / unique constraint violations.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly BorrowlyDbContext _dbContext;

    public BorrowingRepository(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<BorrowingRequest?> GetByIdAsync(int requestId, CancellationToken ct = default)
        => WithDetails(_dbContext.BorrowingRequests)
            .SingleOrDefaultAsync(r => r.RequestId == requestId, ct);

    public Task<bool> HasActiveBorrowingAsync(int equipmentId, CancellationToken ct = default)
        => _dbContext.BorrowingRequests.AnyAsync(
            r => r.EquipmentId == equipmentId
                && (r.Status == BorrowingStatus.Approved
                    || r.Status == BorrowingStatus.HandedOver),
            ct);

    public async Task<IReadOnlyList<BorrowingRequest>> GetOutgoingAsync(
        int borrowerId, CancellationToken ct = default)
        => await WithDetails(_dbContext.BorrowingRequests.AsNoTracking())
            .Where(r => r.BorrowerId == borrowerId)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<BorrowingRequest>> GetIncomingAsync(
        int ownerId, CancellationToken ct = default)
        => await WithDetails(_dbContext.BorrowingRequests.AsNoTracking())
            .Where(r => r.Equipment.OwnerId == ownerId)
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync(ct);

    public async Task AddAsync(BorrowingRequest request, CancellationToken ct = default)
        => await _dbContext.BorrowingRequests.AddAsync(request, ct);

    public async Task ApproveAsync(
        BorrowingRequest request, int approvedDurationDays, CancellationToken ct = default)
    {
        request.Approve(approvedDurationDays);

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new DuplicateActiveBorrowingException(request.EquipmentId);
        }
    }

    public async Task RejectAsync(BorrowingRequest request, CancellationToken ct = default)
    {
        request.Reject();
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task CancelAsync(BorrowingRequest request, CancellationToken ct = default)
    {
        request.Cancel();
        await _dbContext.SaveChangesAsync(ct);
    }

    public async Task AddHandoverRecordAsync(HandoverRecord record, CancellationToken ct = default)
        => await _dbContext.HandoverRecords.AddAsync(record, ct);

    public async Task AddReturnRecordAsync(ReturnRecord record, CancellationToken ct = default)
        => await _dbContext.ReturnRecords.AddAsync(record, ct);

    public async Task<IReadOnlyList<BorrowingRequest>> GetDisputedAsync(CancellationToken ct = default)
        => await WithDetails(_dbContext.BorrowingRequests.AsNoTracking())
            .Where(r => r.ReturnRecord != null && r.ReturnRecord.DisputeStatus != DisputeStatus.None)
            .OrderBy(r => r.ReturnRecord!.DisputeStatus == DisputeStatus.Open ? 0 : 1)
            .ThenByDescending(r => r.RequestedAt)
            .ToListAsync(ct);

    private static IQueryable<BorrowingRequest> WithDetails(IQueryable<BorrowingRequest> query)
    => query
        .Include(r => r.Equipment).ThenInclude(e => e.Owner)
        .Include(r => r.Borrower)
        .Include(r => r.HandoverRecord)
        .Include(r => r.ReturnRecord);

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is SqlException sqlEx
            && (sqlEx.Number == UniqueIndexViolation
                || sqlEx.Number == UniqueConstraintViolation)
            && sqlEx.Message.Contains(
                "'IX_BORROWING_REQUEST_EquipmentId'",
                StringComparison.OrdinalIgnoreCase);
}