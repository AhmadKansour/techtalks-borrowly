
using Borrowly.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Fixtures;

public sealed class SqlServerTestDatabaseFixture : IAsyncLifetime
{
    private const string TestDatabasePrefix = "Borrowly_IntegrationTests_";

    private readonly string _connectionString;
    private bool _initializationAttempted;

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

        var builder = new SqlConnectionStringBuilder(baseConnectionString);

        if (!string.Equals(
            builder.InitialCatalog,
            "master",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The test base connection must target the master database.");
        }

        DatabaseName = $"{TestDatabasePrefix}{Guid.NewGuid():N}";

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
        ValidateTestDatabaseName();

        _initializationAttempted = true;

        await using var context = CreateContext();

        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (!_initializationAttempted)
        {
            return;
        }

        ValidateTestDatabaseName();

        await using var context = CreateContext();

        if (await context.Database.CanConnectAsync())
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    private void ValidateTestDatabaseName()
    {
        if (!DatabaseName.StartsWith(
                TestDatabasePrefix,
                StringComparison.Ordinal)
            || !Guid.TryParseExact(
                DatabaseName[TestDatabasePrefix.Length..],
                "N",
                out _))
        {
            throw new InvalidOperationException(
                "Database cleanup blocked: invalid integration-test database name.");
        }
    }
}
