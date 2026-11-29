using Borrowly.Application.Common.Interfaces;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Borrowly.Infrastructure.Persistence;

/// <summary>
/// Seeds default equipment categories and optional development accounts.
/// </summary>
public static class DatabaseSeeder
{
    private static readonly string[] DefaultCategories =
    [
        "Electronics", "Books", "Engineering Tools", "Laboratory Equipment",
        "Sports Equipment", "Calculators", "Computer Accessories",
        "Photography Equipment", "Drawing Tools", "Other"
    ];

    public static void SeedCategories(BorrowlyDbContext dbContext)
    {
        var names = dbContext.Categories.Select(category => category.Name).ToList();
        dbContext.Categories.AddRange(GetMissingCategories(names));
        dbContext.SaveChanges();
    }

    public static async Task SeedCategoriesAsync(BorrowlyDbContext dbContext, CancellationToken ct = default)
    {
        var names = await dbContext.Categories.Select(category => category.Name).ToListAsync(ct);
        await dbContext.Categories.AddRangeAsync(GetMissingCategories(names), ct);
        await dbContext.SaveChangesAsync(ct);
    }

    private static IEnumerable<Category> GetMissingCategories(IEnumerable<string> existingNames)
    {
        var names = existingNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return DefaultCategories.Where(name => !names.Contains(name)).Select(name => new Category(name));
    }

    public static async Task SeedTestUsersAsync(IServiceProvider serviceProvider, CancellationToken ct = default)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BorrowlyDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeeder");

        if (!dbContext.Database.IsRelational())
            return;

        if (!await dbContext.Database.CanConnectAsync(ct))
        {
            logger.LogWarning("Skipping test user seeding because database connection is unavailable.");
            return;
        }

        var pending = await dbContext.Database.GetPendingMigrationsAsync(ct);
        if (pending.Any())
        {
            logger.LogInformation("Applying pending EF Core migrations before seeding test users.");
            await dbContext.Database.MigrateAsync(ct);
        }

        var now = DateTime.UtcNow;

        await EnsureUserExistsAsync(
            dbContext,
            passwordHasher,
            logger,
            fullName: "Borrowly Admin",
            email: "admin@gmail.com",
            phoneNumber: "96170000001",
            password: "Admin@12345",
            role: UserRole.Admin,
            utcNow: now,
            ct: ct);

        await EnsureUserExistsAsync(
            dbContext,
            passwordHasher,
            logger,
            fullName: "Demo Student",
            email: "student@gmail.com",
            phoneNumber: "96170000002",
            password: "Student@12345",
            role: UserRole.Student,
            utcNow: now,
            ct: ct);

        await dbContext.SaveChangesAsync(ct);
    }

    private static async Task EnsureUserExistsAsync(
        BorrowlyDbContext dbContext,
        IPasswordHasherService passwordHasher,
        ILogger logger,
        string fullName,
        string email,
        string phoneNumber,
        string password,
        UserRole role,
        DateTime utcNow,
        CancellationToken ct)
    {
        var exists = await dbContext.Users.AnyAsync(
            u => u.Email == email || u.PhoneNumber == phoneNumber,
            ct);

        if (exists)
            return;

        var user = new User(fullName, email, "PENDING_HASH", phoneNumber, role);
        user.ChangePassword(passwordHasher.HashPassword(user, password), utcNow);
        user.MarkEmailVerified(utcNow);

        await dbContext.Users.AddAsync(user, ct);
        logger.LogInformation("Seeded default {Role} test user '{Email}'.", role, email);
    }
}
