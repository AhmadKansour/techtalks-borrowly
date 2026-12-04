using Borrowly.Application.Common.Exceptions;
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
