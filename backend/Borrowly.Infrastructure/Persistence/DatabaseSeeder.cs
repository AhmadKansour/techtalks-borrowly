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

    /// <summary>
    /// Seeds optional demo data for local development and frontend manual testing.
    /// Idempotent: skips entirely if demo marker user already exists.
    /// </summary>
    public static async Task SeedDemoDataAsync(
        IServiceProvider serviceProvider,
        CancellationToken ct = default)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BorrowlyDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("DatabaseSeeder");

        if (!dbContext.Database.IsRelational())
            return;

        if (!await dbContext.Database.CanConnectAsync(ct))
        {
            logger.LogWarning("Skipping demo data seeding because database connection is unavailable.");
            return;
        }

        // Marker check: if lender1 already exists, demo data was already seeded.
        if (await dbContext.Users.AnyAsync(u => u.Email == "lender1@gmail.com", ct))
        {
            logger.LogInformation("Demo data already present, skipping.");
            return;
        }

        var now = DateTime.UtcNow;

        // 1. Demo users (all Students so they can lend AND borrow).
        var lender1 = NewDemoUser(
            "Lender One", "lender1@gmail.com", "96170000010", "Lender@12345", passwordHasher, now);
        var lender2 = NewDemoUser(
            "Lender Two", "lender2@gmail.com", "96170000011", "Lender@12345", passwordHasher, now);
        var borrower = NewDemoUser(
            "Demo Borrower", "borrower@gmail.com", "96170000012", "Borrower@12345", passwordHasher, now);

        dbContext.Users.AddRange(lender1, lender2, borrower);
        await dbContext.SaveChangesAsync(ct);

        // 2. Categories (must exist — seeded by migrations).
        var electronics = await dbContext.Categories.SingleAsync(c => c.Name == "Electronics", ct);
        var books = await dbContext.Categories.SingleAsync(c => c.Name == "Books", ct);
        var engineeringTools = await dbContext.Categories.SingleAsync(c => c.Name == "Engineering Tools", ct);

        // 3. Equipment items spread across owners.
        var calculator = new Equipment(
            lender1.UserId, electronics.CategoryId,
            "TI-84 Plus Calculator",
            "Scientific graphing calculator in excellent condition. Includes USB cable.");
        var arduino = new Equipment(
            lender1.UserId, electronics.CategoryId,
            "Arduino Uno Starter Kit",
            "Complete Arduino starter kit with breadboard, sensors, and jumper wires.");
        var textbook = new Equipment(
            lender2.UserId, books.CategoryId,
            "Stewart Calculus 8th Edition",
            "Calculus: Early Transcendentals. Light highlighting in chapters 1-3.");
        var multimeter = new Equipment(
            lender2.UserId, engineeringTools.CategoryId,
            "Fluke 117 Digital Multimeter",
            "True RMS multimeter. Used for one semester only.");
        var breadboard = new Equipment(
            lender2.UserId, electronics.CategoryId,
            "Breadboard & Jumper Wire Kit",
            "830-point breadboard with 120 assorted jumper wires.");

        dbContext.Equipments.AddRange(calculator, arduino, textbook, multimeter, breadboard);
        await dbContext.SaveChangesAsync(ct);

        // 4. Borrowing requests in different lifecycle states.

        // 4a. Pending — borrower wants calculator (lender1 to approve)
        var pendingRequest = new BorrowingRequest(
            calculator.EquipmentId, borrower.UserId, 7);
        dbContext.BorrowingRequests.Add(pendingRequest);

        // 4b. Approved — borrower got textbook (lender2 approved, not yet handed over)
        var approvedRequest = new BorrowingRequest(
            textbook.EquipmentId, borrower.UserId, 14);
        approvedRequest.Approve(14);
        dbContext.BorrowingRequests.Add(approvedRequest);

        // 4c. Rejected — borrower asked for arduino, lender1 declined
        var rejectedRequest = new BorrowingRequest(
            arduino.EquipmentId, borrower.UserId, 3);
        rejectedRequest.Reject();
        dbContext.BorrowingRequests.Add(rejectedRequest);

        // 4d. HandedOver — borrower currently has the multimeter (equipment OnLoan)
        var handedOverRequest = new BorrowingRequest(
            multimeter.EquipmentId, borrower.UserId, 5);
        handedOverRequest.Approve(5);
        handedOverRequest.MarkAsHandedOver();
        multimeter.MarkAsOnLoan();
        dbContext.BorrowingRequests.Add(handedOverRequest);

        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation(
            "Seeded demo data: 3 users, 5 equipment items, 4 borrowing requests " +
            "(1 Pending, 1 Approved, 1 Rejected, 1 HandedOver).");
    }

    private static User NewDemoUser(
        string fullName,
        string email,
        string phoneNumber,
        string password,
        IPasswordHasherService passwordHasher,
        DateTime utcNow)
    {
        var user = new User(fullName, email, "PENDING_HASH", phoneNumber, UserRole.Student);
        user.ChangePassword(passwordHasher.HashPassword(user, password), utcNow);
        user.MarkEmailVerified(utcNow);
        return user;
    }
}
