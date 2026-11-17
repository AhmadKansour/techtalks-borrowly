
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.Data;

public class BorrowlyDbContext : DbContext
{
    public BorrowlyDbContext(
        DbContextOptions<BorrowlyDbContext> options)
        : base(options)
    {
    }
}
