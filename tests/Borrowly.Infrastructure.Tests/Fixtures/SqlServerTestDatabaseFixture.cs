
using Borrowly.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Fixtures;

public sealed class SqlServerTestDatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString;

    public string DatabaseName { get; }

    public SqlServerTestDatabaseFixture()
    {
        var baseConnectionString =
            Environment.GetEnvironmentVariable(
                "BORROWLY_TEST_BASE_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(baseConnectionString))
        {
            throw new InvalidOperationException(
                "Set BORROWLY_TEST_BASE_CONNECTION_STRING before running database tests.");
        }

        var builder = new SqlConnectionStringBuilder(
            baseConnectionString);

        if (!string.Equals(
            builder.InitialCatalog,
            "master",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The test base connection must target the master database.");
        }

        DatabaseName =
            $"Borrowly_IntegrationTests_{Guid.NewGuid():N}";

        builder.InitialCatalog = DatabaseName;

        _connectionString = builder.ConnectionString;
    }

    public BorrowlyDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BorrowlyDbContext>()
            .UseSqlServer(_connectionString)
            .Options;

        return new BorrowlyDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();

        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var context = CreateContext();

        await context.Database.EnsureDeletedAsync();
    }
}
