using Borrowly.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Infrastructure.Persistence;

public class BorrowlyDbContext : DbContext
{
    public BorrowlyDbContext(
        DbContextOptions<BorrowlyDbContext> options)
        : base(options)
    {
    }

    // Main Entities
    public DbSet<User> Users => Set<User>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Equipment> Equipments => Set<Equipment>();

    public DbSet<EquipmentImage> EquipmentImages => Set<EquipmentImage>();

    public DbSet<BorrowingRequest> BorrowingRequests => Set<BorrowingRequest>();

    public DbSet<HandoverRecord> HandoverRecords => Set<HandoverRecord>();

    public DbSet<ReturnRecord> ReturnRecords => Set<ReturnRecord>();

    // Authentication & Verification Entities
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<EmailVerificationCode> EmailVerificationCodes => Set<EmailVerificationCode>();

    // Local Notifications
    public DbSet<Notification> Notifications => Set<Notification>();

    // Borrowing Chat & Moderation
    public DbSet<BorrowingChat> BorrowingChats => Set<BorrowingChat>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Automatically discover and apply all IEntityTypeConfiguration classes
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(BorrowlyDbContext).Assembly);
    }
}
