using Borrowly.Application.Common.Interfaces;

namespace Borrowly.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly BorrowlyDbContext _dbContext;

    public UnitOfWork(BorrowlyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        _dbContext.SaveChangesAsync(ct);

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
