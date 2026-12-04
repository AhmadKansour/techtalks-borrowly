using Borrowly.Application.Common.Exceptions;
using Borrowly.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Borrowly.Application.Common.Interfaces;

namespace Borrowly.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly BorrowlyDbContext _dbContext;

    public UnitOfWork(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            ProtectBorrowingLifecycleConcurrency();
            return await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException sqlEx
            && (sqlEx.Number == 2601 || sqlEx.Number == 2627)
            && sqlEx.Message.Contains(
                "UX_BORROWING_REQUEST_Pending",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException(
                "You already have a pending request for this equipment.",
                "DUPLICATE_PENDING_REQUEST");
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException sqlEx
            && (sqlEx.Number == 2601 || sqlEx.Number == 2627)
            && ex.Entries.Any(entry =>
                entry.Entity is HandoverRecord
                || entry.Entity is ReturnRecord))
        {
            throw new ConflictException(
                "Another lifecycle operation has already updated this request. Please refresh and try again.",
                "CONCURRENCY_CONFLICT");
        }
    }

    private void ProtectBorrowingLifecycleConcurrency()
    {
        var handoverRequestIds = _dbContext.ChangeTracker
            .Entries<HandoverRecord>()
            .Where(entry => entry.State == EntityState.Added
                || entry.State == EntityState.Modified)
            .Select(entry => entry.Entity.RequestId);

        var returnRequestIds = _dbContext.ChangeTracker
            .Entries<ReturnRecord>()
            .Where(entry => entry.State == EntityState.Added
                || entry.State == EntityState.Modified)
            .Select(entry => entry.Entity.RequestId);

        var affectedRequestIds = handoverRequestIds
            .Concat(returnRequestIds)
            .ToHashSet();

        if (affectedRequestIds.Count == 0)
            return;

        foreach (var entry in _dbContext.ChangeTracker
                     .Entries<BorrowingRequest>())
        {
            if (entry.State != EntityState.Added
                && affectedRequestIds.Contains(entry.Entity.RequestId))
            {
                entry.Property(request => request.Status)
                    .IsModified = true;
            }
        }
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default)
    {
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            await action(ct);
            return;
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            await action(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
