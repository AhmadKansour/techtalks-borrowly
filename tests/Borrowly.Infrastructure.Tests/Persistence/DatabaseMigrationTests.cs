
using Borrowly.Infrastructure.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.Persistence;

public class DatabaseMigrationTests
    : IClassFixture<SqlServerTestDatabaseFixture>
{
    private readonly SqlServerTestDatabaseFixture _fixture;

    public DatabaseMigrationTests(
        SqlServerTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Database_ShouldConnect_AndHaveAllMigrationsApplied()
    {
        // Arrange
        await using var context = _fixture.CreateContext();

        // Act
        var canConnect =
            await context.Database.CanConnectAsync();

        var appliedMigrations =
            context.Database.GetAppliedMigrations();

        var pendingMigrations =
            context.Database.GetPendingMigrations();

        // Assert
        Assert.True(canConnect);
        Assert.NotEmpty(appliedMigrations);
        Assert.Empty(pendingMigrations);
    }
}
