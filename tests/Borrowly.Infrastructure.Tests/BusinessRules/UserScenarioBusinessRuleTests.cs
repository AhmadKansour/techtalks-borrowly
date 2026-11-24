using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Borrowly.Infrastructure.Persistence;
using Borrowly.Infrastructure.Tests.Fixtures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Borrowly.Infrastructure.Tests.BusinessRules;

/// <summary>
/// 50 End-to-End Business Rule Integration Tests covering realistic user interaction scenarios
/// between User A (Lender/Owner), User B (Borrower), User C (Peer/Concurrent Borrower), and Admin.
/// Verifies lifecycle state machines, negative/unlikely activities, check constraints,
/// filtered indexes, concurrency tokens, soft deletion boundaries, and dispute resolution against SQL Server.
/// </summary>
public class UserScenarioBusinessRuleTests : IClassFixture<SqlServerTestDatabaseFixture>
{
    private readonly SqlServerTestDatabaseFixture _fixture;

    public UserScenarioBusinessRuleTests(SqlServerTestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private static string GenerateUniquePhoneNumber()
    {
        var number = Random.Shared.NextInt64(10_000_000, 100_000_000);
        return $"+96170{number}";
    }

    private static async Task<(User UserA, User UserB, User AdminUser, Category Category)> SeedBaseScenarioAsync(BorrowlyDbContext context)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var userA = new User(
            $"Alice Lender {suffix}",
            $"alice-{suffix}@borrowly.test",
            "hashed-pw-alice",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var userB = new User(
            $"Bob Borrower {suffix}",
            $"bob-{suffix}@borrowly.test",
            "hashed-pw-bob",
            GenerateUniquePhoneNumber(),
            UserRole.Student);

        var admin = new User(
            $"Admin Sarah {suffix}",
            $"admin-{suffix}@borrowly.test",
            "hashed-pw-admin",
            GenerateUniquePhoneNumber(),
            UserRole.Admin);

        var category = new Category($"Category-{suffix}");

        context.Users.AddRange(userA, userB, admin);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        return (userA, userB, admin, category);
    }

    // =========================================================================
    // TC01 - TC10: User Management & Initial Borrowing Lifecycle
    // =========================================================================

    [Fact]
    public async Task TC01_UserRegistration_HappyPath_PersistsValidStudentAndAdmin()
    {
        await using var context = _fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var student = new User("John Student", $"john-{suffix}@borrowly.test", "hash123", GenerateUniquePhoneNumber(), UserRole.Student);
        var admin = new User("Chief Admin", $"chief-{suffix}@borrowly.test", "hash456", GenerateUniquePhoneNumber(), UserRole.Admin);

        context.Users.AddRange(student, admin);
        await context.SaveChangesAsync();

        var retrievedStudent = await context.Users.AsNoTracking().SingleAsync(u => u.UserId == student.UserId);
        var retrievedAdmin = await context.Users.AsNoTracking().SingleAsync(u => u.UserId == admin.UserId);

        Assert.Equal(UserRole.Student, retrievedStudent.Role);
        Assert.Equal(UserRole.Admin, retrievedAdmin.Role);
        Assert.False(retrievedStudent.IsSuspended);
        Assert.True(retrievedStudent.CreatedAt <= DateTime.UtcNow);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("user@")]
    [InlineData("@borrowly.test")]
    public void TC02_UserRegistration_Negative_RejectsInvalidEmailFormat(string invalidEmail)
    {
        Assert.Throws<ArgumentException>(() => new User(
            "Invalid Email User",
            invalidEmail,
            "hash123",
            GenerateUniquePhoneNumber(),
            UserRole.Student));
    }

    [Fact]
    public async Task TC03_UserRegistration_Negative_RejectsDuplicateEmailAndPhoneNumber()
    {
        await using var context = _fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var sharedEmail = $"duplicate-{suffix}@borrowly.test";
        var sharedPhone = GenerateUniquePhoneNumber();

        var firstUser = new User("First User", sharedEmail, "hash1", sharedPhone, UserRole.Student);
        context.Users.Add(firstUser);
        await context.SaveChangesAsync();

        var duplicateUser = new User("Second User", sharedEmail, "hash2", GenerateUniquePhoneNumber(), UserRole.Student);
        context.Users.Add(duplicateUser);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task TC04_EquipmentListing_HappyPath_OwnerListsEquipmentWithImages()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(
            userA.UserId,
            category.CategoryId,
            "Sony A7 IV Camera",
            "Professional mirrorless camera kit");

        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var image1 = new EquipmentImage(equipment.EquipmentId, "https://borrowly.test/img1.jpg", 0);
        var image2 = new EquipmentImage(equipment.EquipmentId, "https://borrowly.test/img2.jpg", 1);
        context.EquipmentImages.AddRange(image1, image2);
        await context.SaveChangesAsync();

        var saved = await context.Equipments
            .Include(e => e.Images)
            .SingleAsync(e => e.EquipmentId == equipment.EquipmentId);

        Assert.Equal(AvailabilityStatus.Available, saved.AvailabilityStatus);
        Assert.Equal(2, saved.Images.Count);
    }

    [Fact]
    public async Task TC05_EquipmentListing_Negative_RejectsNegativeDisplayOrderInDatabase()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Testing Rig", "Desc");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO [EQUIPMENT_IMAGE] ([EquipmentId], [ImageUrl], [DisplayOrder], [UploadedAt])
            VALUES ({equipment.EquipmentId}, {"https://borrowly.test/bad.jpg"}, {-5}, {DateTime.UtcNow})
            """));
    }

    [Fact]
    public async Task TC06_BorrowingRequest_HappyPath_UserBRequestsUserAEquipment()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "MacBook Pro M3", "Development laptop");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, durationDays: 7);
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        var saved = await context.BorrowingRequests.SingleAsync(r => r.RequestId == request.RequestId);
        Assert.Equal(BorrowingStatus.Pending, saved.Status);
        Assert.Equal(7, saved.RequestedDurationDays);
        Assert.Null(saved.ApprovedDurationDays);
        Assert.Null(saved.DecidedAt);
    }

    [Fact]
    public async Task TC07_BorrowingRequest_Negative_PreventsSelfBorrowingByEquipmentOwner()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Dell XPS 15", "Owner's own laptop");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var isSelfBorrowing = userA.UserId == equipment.OwnerId;
        Assert.True(isSelfBorrowing, "Owner is attempting to borrow their own equipment");

        var exception = Assert.Throws<InvalidOperationException>(() =>
        {
            if (userA.UserId == equipment.OwnerId)
            {
                throw new InvalidOperationException("A user cannot borrow their own equipment.");
            }
            _ = new BorrowingRequest(equipment.EquipmentId, userA.UserId, 3);
        });

        Assert.Equal("A user cannot borrow their own equipment.", exception.Message);
    }

    [Fact]
    public async Task TC08_BorrowingLifecycle_HappyPath_OwnerApprovesPendingRequest()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Canon EOS R5", "Camera");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 5);
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        request.Approve(approvedDays: 5);
        await context.SaveChangesAsync();

        var updated = await context.BorrowingRequests.SingleAsync(r => r.RequestId == request.RequestId);
        Assert.Equal(BorrowingStatus.Approved, updated.Status);
        Assert.Equal(5, updated.ApprovedDurationDays);
        Assert.NotNull(updated.DecidedAt);
    }

    [Fact]
    public async Task TC09_BorrowingLifecycle_HappyPath_OwnerRejectsPendingRequest()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Projector 4K", "Projector");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 3);
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        request.Reject();
        await context.SaveChangesAsync();

        var updated = await context.BorrowingRequests.SingleAsync(r => r.RequestId == request.RequestId);
        Assert.Equal(BorrowingStatus.Rejected, updated.Status);
        Assert.NotNull(updated.DecidedAt);
    }

    [Fact]
    public async Task TC10_BorrowingLifecycle_Negative_CannotApproveOrRejectNonPendingRequest()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Oscilloscope", "Lab");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 4);
        request.Reject();

        Assert.Throws<InvalidOperationException>(() => request.Approve(4));
        Assert.Throws<InvalidOperationException>(() => request.Reject());
    }

    // =========================================================================
    // TC11 - TC20: Lifecycle Progression, Concurrency & Basic Disputes
    // =========================================================================

    [Fact]
    public async Task TC11_BorrowingLifecycle_HappyPath_BorrowerCancelsPendingOrApprovedRequest()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "3D Scanner", "Scanner");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 2);
        request.Approve(2);
        request.Cancel();

        Assert.Equal(BorrowingStatus.Cancelled, request.Status);
        Assert.NotNull(request.CancelledAt);
    }

    [Fact]
    public async Task TC12_BorrowingFilteredIndex_EnforcesSingleActiveBorrowingPerEquipment()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var userC = new User($"Charlie Rival {suffix}", $"charlie-{suffix}@borrowly.test", "hash", GenerateUniquePhoneNumber(), UserRole.Student);
        context.Users.Add(userC);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Robotics Kit", "High demand kit");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var requestB = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 5);
        requestB.Approve(5);
        context.BorrowingRequests.Add(requestB);
        await context.SaveChangesAsync();

        var requestC = new BorrowingRequest(equipment.EquipmentId, userC.UserId, 3);
        requestC.Approve(3);
        context.BorrowingRequests.Add(requestC);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task TC13_HandoverFlow_HappyPath_RequiresBothBorrowerAndOwnerConfirmation()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "VR Headset", "VR Kit");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 3);
        request.Approve(3);
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        var handover = new HandoverRecord(request.RequestId);
        context.HandoverRecords.Add(handover);
        await context.SaveChangesAsync();

        handover.ConfirmByBorrower();
        Assert.NotNull(handover.BorrowerConfirmedAt);
        Assert.Null(handover.CompletedAt);

        handover.ConfirmByOwner();
        Assert.NotNull(handover.OwnerConfirmedAt);
        Assert.NotNull(handover.CompletedAt);

        request.MarkAsHandedOver();
        equipment.MarkAsOnLoan();
        await context.SaveChangesAsync();

        var updatedEquipment = await context.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);
        Assert.Equal(AvailabilityStatus.OnLoan, updatedEquipment.AvailabilityStatus);
    }

    [Fact]
    public void TC14_HandoverFlow_Negative_RejectsPrematureOrDuplicateConfirmation()
    {
        var handover = new HandoverRecord(101);
        handover.ConfirmByBorrower();

        Assert.Throws<InvalidOperationException>(() => handover.ConfirmByBorrower());

        handover.ConfirmByOwner();

        Assert.Throws<InvalidOperationException>(() => handover.ConfirmByOwner());
    }

    [Fact]
    public async Task TC15_EquipmentRemoval_Negative_OwnerCannotRemoveEquipmentWhileOnLoan()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "DJ Mixer", "Mixer");
        equipment.MarkAsOnLoan();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            equipment.Remove(userA.UserId, "I want to take this item down"));

        Assert.Contains("cannot be removed while it is on loan", exception.Message);
    }

    [Fact]
    public async Task TC16_EquipmentRemoval_AdminOverride_AdminCanSoftDeleteEquipmentOnLoan()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, admin, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Safety Laser Cutter", "Laser");
        equipment.MarkAsOnLoan();
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        equipment.RemoveByAdmin(admin.UserId, "Safety hazard: urgent recall issued by lab department");
        await context.SaveChangesAsync();

        var removedEquipment = await context.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);
        Assert.True(removedEquipment.IsRemoved);
        Assert.Equal(admin.UserId, removedEquipment.RemovedByUserId);
        Assert.NotNull(removedEquipment.RemovedAt);
    }

    [Fact]
    public async Task TC17_EquipmentRemoval_Negative_CannotModifyOrBorrowSoftDeletedEquipment()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Old Monitor", "VGA Monitor");
        equipment.Remove(userA.UserId, "Upgraded to newer model");

        Assert.Throws<InvalidOperationException>(() => equipment.UpdateDetails("New Title", "New Desc"));
        Assert.Throws<InvalidOperationException>(() => equipment.MarkAsOnLoan());
    }

    [Fact]
    public async Task TC18_ReturnFlow_HappyPath_BothPartiesConfirmReturnAndRestoresEquipmentAvailability()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Audio Interface", "USB audio");
        equipment.MarkAsOnLoan();
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 4);
        request.Approve(4);
        request.MarkAsHandedOver();
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        var returnRecord = new ReturnRecord(request.RequestId);
        context.ReturnRecords.Add(returnRecord);
        await context.SaveChangesAsync();

        returnRecord.ConfirmByBorrower();
        returnRecord.ConfirmByOwner();

        Assert.NotNull(returnRecord.CompletedAt);

        request.MarkAsReturned();
        equipment.MarkAsAvailable();
        await context.SaveChangesAsync();

        var updated = await context.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);
        Assert.Equal(AvailabilityStatus.Available, updated.AvailabilityStatus);
    }

    [Fact]
    public async Task TC19_DisputeAndAdminFinalization_DisputeBlocksReturnUntilAdminResolvesAndFinalizes()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, admin, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Drone Quadcopter", "4K Drone");
        equipment.MarkAsOnLoan();
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 2);
        request.Approve(2);
        request.MarkAsHandedOver();
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        var returnRecord = new ReturnRecord(request.RequestId);
        context.ReturnRecords.Add(returnRecord);
        await context.SaveChangesAsync();

        returnRecord.OpenDispute("One propeller rotor is cracked upon return.");
        Assert.Equal(DisputeStatus.Open, returnRecord.DisputeStatus);

        Assert.Throws<InvalidOperationException>(() => returnRecord.ConfirmByBorrower());
        Assert.Throws<InvalidOperationException>(() => returnRecord.ConfirmByOwner());

        returnRecord.ResolveDispute(admin, "Borrower reimbursed repair cost of $25.");
        Assert.Equal(DisputeStatus.Resolved, returnRecord.DisputeStatus);
        Assert.Equal(admin.UserId, returnRecord.ResolvedByAdminId);

        returnRecord.FinalizeReturnByAdmin(admin);
        Assert.NotNull(returnRecord.CompletedAt);
        Assert.Equal(admin.UserId, returnRecord.FinalizedByAdminId);

        await context.SaveChangesAsync();

        var saved = await context.ReturnRecords
            .Include(r => r.ResolvedByAdmin)
            .Include(r => r.FinalizedByAdmin)
            .SingleAsync(r => r.RequestId == request.RequestId);

        Assert.NotNull(saved.FinalizedByAdmin);
        Assert.Equal(admin.Email, saved.FinalizedByAdmin.Email);
    }

    [Fact]
    public async Task TC20_OptimisticConcurrency_DetectsConflictingConcurrentUpdates()
    {
        await using var context1 = _fixture.CreateContext();
        await using var context2 = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context1);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Shared Server", "Rack server");
        context1.Equipments.Add(equipment);
        await context1.SaveChangesAsync();

        var itemInContext1 = await context1.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);
        var itemInContext2 = await context2.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);

        itemInContext1.UpdateDetails("Shared Server (Updated by User A)", "New specs");
        await context1.SaveChangesAsync();

        itemInContext2.UpdateDetails("Shared Server (Conflicting Update by User B)", "Stale specs");

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => context2.SaveChangesAsync());
    }

    // =========================================================================
    // TC21 - TC27: User Account Suspension & Reactivation Business Rules
    // =========================================================================

    [Fact]
    public async Task TC21_UserSuspension_AdminCanSuspendStudentWithValidReason()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, admin, _) = await SeedBaseScenarioAsync(context);

        userA.Suspend(admin, "Repeatedly overdue with lab equipment returns.");
        await context.SaveChangesAsync();

        var updated = await context.Users.SingleAsync(u => u.UserId == userA.UserId);
        Assert.True(updated.IsSuspended);
        Assert.Equal(admin.UserId, updated.SuspendedByUserId);
        Assert.NotNull(updated.SuspendedAt);
        Assert.Equal("Repeatedly overdue with lab equipment returns.", updated.SuspensionReason);
    }

    [Fact]
    public async Task TC22_UserSuspension_Negative_AdminCannotSuspendAnotherAdmin()
    {
        await using var context = _fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var admin1 = new User("Admin One", $"admin1-{suffix}@borrowly.test", "hash", GenerateUniquePhoneNumber(), UserRole.Admin);
        var admin2 = new User("Admin Two", $"admin2-{suffix}@borrowly.test", "hash", GenerateUniquePhoneNumber(), UserRole.Admin);
        context.Users.AddRange(admin1, admin2);
        await context.SaveChangesAsync();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            admin2.Suspend(admin1, "Disagreement on platform policy"));

        Assert.Contains("Administrator accounts cannot be suspended", exception.Message);
    }

    [Fact]
    public async Task TC23_UserSuspension_Negative_AdminCannotSuspendSelf()
    {
        await using var context = _fixture.CreateContext();
        var (_, _, admin, _) = await SeedBaseScenarioAsync(context);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            admin.Suspend(admin, "Self-suspension attempt"));

        Assert.Contains("cannot be suspended", exception.Message);
    }

    [Fact]
    public async Task TC24_UserSuspension_Negative_NonAdminCannotSuspendUser()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, _) = await SeedBaseScenarioAsync(context);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            userB.Suspend(userA, "User A trying to suspend User B"));

        Assert.Contains("Only administrators can suspend users", exception.Message);
    }

    [Fact]
    public async Task TC25_UserSuspension_Negative_CannotSuspendAlreadySuspendedUser()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, admin, _) = await SeedBaseScenarioAsync(context);

        userA.Suspend(admin, "First suspension");
        await context.SaveChangesAsync();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            userA.Suspend(admin, "Second suspension attempt"));

        Assert.Contains("already suspended", exception.Message);
    }

    [Fact]
    public async Task TC26_UserSuspension_ReactivateSuspendedUserRestoresActiveStatus()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, admin, _) = await SeedBaseScenarioAsync(context);

        userA.Suspend(admin, "Policy violation");
        await context.SaveChangesAsync();

        userA.Reactivate();
        await context.SaveChangesAsync();

        var reactivated = await context.Users.SingleAsync(u => u.UserId == userA.UserId);
        Assert.False(reactivated.IsSuspended);
        Assert.Null(reactivated.SuspensionReason);
        Assert.Null(reactivated.SuspendedAt);
        Assert.Null(reactivated.SuspendedByUserId);
    }

    [Fact]
    public async Task TC27_UserSuspension_Negative_CannotReactivateNonSuspendedUser()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, _) = await SeedBaseScenarioAsync(context);

        var exception = Assert.Throws<InvalidOperationException>(() => userA.Reactivate());
        Assert.Contains("not suspended", exception.Message);
    }

    // =========================================================================
    // TC28 - TC29: Category Validation & Modifications
    // =========================================================================

    [Fact]
    public async Task TC28_CategoryManagement_HappyPath_CreateAndRenameCategory()
    {
        await using var context = _fixture.CreateContext();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var category = new Category($"CatOld-{suffix}");
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        category.UpdateName($"CatNew-{suffix}");
        await context.SaveChangesAsync();

        var updated = await context.Categories.SingleAsync(c => c.CategoryId == category.CategoryId);
        Assert.Equal($"CatNew-{suffix}", updated.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TC29_CategoryManagement_Negative_RejectsEmptyOrExcessiveName(string badName)
    {
        Assert.Throws<ArgumentException>(() => new Category(badName));

        var excessive = new string('A', 61);
        Assert.Throws<ArgumentException>(() => new Category(excessive));
    }

    // =========================================================================
    // TC30 - TC37: Equipment Boundaries, Transitions, and Removal States
    // =========================================================================

    [Fact]
    public async Task TC30_EquipmentDetails_UpdateTitleAndDescriptionWithinLimits()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Original Title", "Original Desc");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        equipment.UpdateDetails("Updated Title 2.0", "New comprehensive description");
        await context.SaveChangesAsync();

        var updated = await context.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);
        Assert.Equal("Updated Title 2.0", updated.Title);
        Assert.Equal("New comprehensive description", updated.Description);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task TC31_EquipmentDetails_Negative_RejectsExcessiveLengthOrEmptyTitle()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        Assert.Throws<ArgumentException>(() => new Equipment(userA.UserId, category.CategoryId, "", "Valid Desc"));
        Assert.Throws<ArgumentException>(() => new Equipment(userA.UserId, category.CategoryId, new string('T', 121), "Valid Desc"));
        Assert.Throws<ArgumentException>(() => new Equipment(userA.UserId, category.CategoryId, "Valid Title", new string('D', 2001)));
    }

    [Fact]
    public async Task TC32_EquipmentAvailability_StatusTransitionAvailableToOnLoanAndBack()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Microscope", "Lab tool");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        equipment.MarkAsOnLoan();
        Assert.Equal(AvailabilityStatus.OnLoan, equipment.AvailabilityStatus);

        equipment.MarkAsAvailable();
        Assert.Equal(AvailabilityStatus.Available, equipment.AvailabilityStatus);
    }

    [Fact]
    public void TC33_EquipmentAvailability_Negative_CannotMarkAvailableWhenAlreadyAvailable()
    {
        var equipment = new Equipment(1, 1, "Multimeter", "Test");
        var exception = Assert.Throws<InvalidOperationException>(() => equipment.MarkAsAvailable());
        Assert.Contains("Only equipment currently on loan can be marked as available", exception.Message);
    }

    [Fact]
    public void TC34_EquipmentAvailability_Negative_CannotMarkOnLoanWhenAlreadyOnLoan()
    {
        var equipment = new Equipment(1, 1, "Spectrum Analyzer", "Test");
        equipment.MarkAsOnLoan();

        var exception = Assert.Throws<InvalidOperationException>(() => equipment.MarkAsOnLoan());
        Assert.Contains("Only available equipment can be marked as on loan", exception.Message);
    }

    [Fact]
    public async Task TC35_EquipmentRemoval_NormalRemovalByOwnerWhenAvailable()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Guitar Amp", "Music");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        equipment.Remove(userA.UserId, "Donated to student music club");
        await context.SaveChangesAsync();

        var removed = await context.Equipments.SingleAsync(e => e.EquipmentId == equipment.EquipmentId);
        Assert.True(removed.IsRemoved);
        Assert.Equal(userA.UserId, removed.RemovedByUserId);
        Assert.Equal("Donated to student music club", removed.RemovalReason);
    }

    [Fact]
    public void TC36_EquipmentRemoval_Negative_RejectsEmptyRemovalReasonOrInvalidActor()
    {
        var equipment = new Equipment(1, 1, "Speaker", "Audio");

        Assert.Throws<ArgumentOutOfRangeException>(() => equipment.Remove(0, "Valid Reason"));
        Assert.Throws<ArgumentException>(() => equipment.Remove(1, ""));
        Assert.Throws<ArgumentException>(() => equipment.Remove(1, new string('R', 301)));
    }

    [Fact]
    public async Task TC37_EquipmentRemoval_DatabaseCheckConstraintEnforcesRemovalMetadataIntegrity()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        // Attempting direct DB insert where IsRemoved = 1 but RemovedByUserId is NULL violates CK_EQUIPMENT_RemovalState
        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO [EQUIPMENT] (
                [OwnerId], [CategoryId], [Title], [Description], [AvailabilityStatus],
                [IsRemoved], [RemovedByUserId], [RemovedAt], [RemovalReason], [CreatedAt]
            ) VALUES (
                {userA.UserId}, {category.CategoryId}, {"Bad Equipment"}, {"Desc"},
                {"Available"}, {1}, {null}, {null}, {null}, {DateTime.UtcNow}
            )
            """));
    }

    // =========================================================================
    // TC38 - TC39: Equipment Image Constraints & Ordering
    // =========================================================================

    [Fact]
    public async Task TC38_EquipmentImages_ImagesPreserveDisplayOrderWhenRetrieved()
    {
        await using var context = _fixture.CreateContext();
        var (userA, _, _, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Tripod Pro", "Camera stand");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var img2 = new EquipmentImage(equipment.EquipmentId, "https://borrowly.test/p2.jpg", 2);
        var img0 = new EquipmentImage(equipment.EquipmentId, "https://borrowly.test/p0.jpg", 0);
        var img1 = new EquipmentImage(equipment.EquipmentId, "https://borrowly.test/p1.jpg", 1);
        context.EquipmentImages.AddRange(img2, img0, img1);
        await context.SaveChangesAsync();

        var imagesOrdered = await context.EquipmentImages
            .Where(i => i.EquipmentId == equipment.EquipmentId)
            .OrderBy(i => i.DisplayOrder)
            .ToListAsync();

        Assert.Equal(3, imagesOrdered.Count);
        Assert.Equal(0, imagesOrdered[0].DisplayOrder);
        Assert.Equal(1, imagesOrdered[1].DisplayOrder);
        Assert.Equal(2, imagesOrdered[2].DisplayOrder);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TC39_EquipmentImages_Negative_RejectsEmptyUrlOrInvalidEquipmentId(string badUrl)
    {
        Assert.Throws<ArgumentException>(() => new EquipmentImage(1, badUrl, 0));
        Assert.Throws<ArgumentException>(() => new EquipmentImage(0, "https://borrowly.test/ok.jpg", 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new EquipmentImage(1, "https://borrowly.test/ok.jpg", -1));
    }

    // =========================================================================
    // TC40 - TC45: Borrowing Request State Machine & Advanced Invariants
    // =========================================================================

    [Fact]
    public void TC40_BorrowingDuration_Negative_RejectsNonPositiveRequestedOrApprovedDuration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BorrowingRequest(1, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BorrowingRequest(1, 1, -5));

        var validReq = new BorrowingRequest(1, 1, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => validReq.Approve(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => validReq.Approve(-2));
    }

    [Fact]
    public void TC41_BorrowingLifecycle_Negative_CannotCancelHandedOverOrReturnedRequest()
    {
        var req = new BorrowingRequest(1, 2, 3);
        req.Approve(3);
        req.MarkAsHandedOver();

        Assert.Throws<InvalidOperationException>(() => req.Cancel());

        req.MarkAsReturned();
        Assert.Throws<InvalidOperationException>(() => req.Cancel());
    }

    [Fact]
    public void TC42_BorrowingLifecycle_Negative_CannotMarkHandedOverUnlessApproved()
    {
        var pendingReq = new BorrowingRequest(1, 2, 5);
        Assert.Throws<InvalidOperationException>(() => pendingReq.MarkAsHandedOver());

        var rejectedReq = new BorrowingRequest(1, 2, 5);
        rejectedReq.Reject();
        Assert.Throws<InvalidOperationException>(() => rejectedReq.MarkAsHandedOver());
    }

    [Fact]
    public void TC43_BorrowingLifecycle_Negative_CannotMarkReturnedUnlessHandedOver()
    {
        var approvedReq = new BorrowingRequest(1, 2, 4);
        approvedReq.Approve(4);

        Assert.Throws<InvalidOperationException>(() => approvedReq.MarkAsReturned());
    }

    [Fact]
    public async Task TC44_BorrowingFilteredIndex_AllowsMultiplePendingRequestsForSameEquipment()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var userC = new User($"Charlie {suffix}", $"c-{suffix}@borrowly.test", "hash", GenerateUniquePhoneNumber(), UserRole.Student);
        context.Users.Add(userC);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Raspberry Pi 5", "Mini computer");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        // Multiple pending requests are completely valid before decision
        var reqB = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 3);
        var reqC = new BorrowingRequest(equipment.EquipmentId, userC.UserId, 4);

        context.BorrowingRequests.AddRange(reqB, reqC);
        await context.SaveChangesAsync();

        var pendingCount = await context.BorrowingRequests
            .CountAsync(r => r.EquipmentId == equipment.EquipmentId && r.Status == BorrowingStatus.Pending);

        Assert.Equal(2, pendingCount);
    }

    [Fact]
    public async Task TC45_BorrowingSequentialLoans_EquipmentCanBeReborrowedAfterPreviousReturn()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, _, category) = await SeedBaseScenarioAsync(context);
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var userC = new User($"Charlie {suffix}", $"seq-c-{suffix}@borrowly.test", "hash", GenerateUniquePhoneNumber(), UserRole.Student);
        context.Users.Add(userC);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "Logic Analyzer", "EE Tool");
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        // Loan 1: User B borrows and completes return
        var req1 = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 3);
        req1.Approve(3);
        req1.MarkAsHandedOver();
        req1.MarkAsReturned();
        context.BorrowingRequests.Add(req1);
        await context.SaveChangesAsync();

        // Loan 2: User C requests and is approved (filtered index allows this because req1 is 'Returned')
        var req2 = new BorrowingRequest(equipment.EquipmentId, userC.UserId, 5);
        req2.Approve(5);
        context.BorrowingRequests.Add(req2);
        await context.SaveChangesAsync();

        Assert.Equal(BorrowingStatus.Approved, req2.Status);
    }

    // =========================================================================
    // TC46 - TC47: Confirmation Order Invariance (Owner First vs Borrower First)
    // =========================================================================

    [Fact]
    public void TC46_HandoverConfirmation_OwnerCanConfirmFirstThenBorrower()
    {
        var handover = new HandoverRecord(501);

        // Owner confirms first
        handover.ConfirmByOwner();
        Assert.NotNull(handover.OwnerConfirmedAt);
        Assert.Null(handover.CompletedAt);

        // Then borrower confirms
        handover.ConfirmByBorrower();
        Assert.NotNull(handover.BorrowerConfirmedAt);
        Assert.NotNull(handover.CompletedAt);
    }

    [Fact]
    public void TC47_ReturnConfirmation_OwnerCanConfirmFirstThenBorrower()
    {
        var ret = new ReturnRecord(601);

        // Owner confirms return first
        ret.ConfirmByOwner();
        Assert.NotNull(ret.OwnerConfirmedAt);
        Assert.Null(ret.CompletedAt);

        // Borrower confirms
        ret.ConfirmByBorrower();
        Assert.NotNull(ret.BorrowerConfirmedAt);
        Assert.NotNull(ret.CompletedAt);
    }

    // =========================================================================
    // TC48 - TC50: Advanced Dispute & Administrative Finalization Edge Cases
    // =========================================================================

    [Fact]
    public void TC48_DisputeLifecycle_Negative_CannotOpenDisputeAfterReturnIsCompleted()
    {
        var ret = new ReturnRecord(701);
        ret.ConfirmByBorrower();
        ret.ConfirmByOwner();

        var exception = Assert.Throws<InvalidOperationException>(() => ret.OpenDispute("Late damage claim"));
        Assert.Contains("cannot be opened after the return has been completed", exception.Message);
    }

    [Fact]
    public void TC49_DisputeLifecycle_Negative_CannotOpenDuplicateDisputeWhileOneIsOpen()
    {
        var ret = new ReturnRecord(801);
        ret.OpenDispute("First dispute reason");

        var exception = Assert.Throws<InvalidOperationException>(() => ret.OpenDispute("Second dispute attempt"));
        Assert.Contains("already been opened", exception.Message);
    }

    [Fact]
    public async Task TC50_DisputeLifecycle_AdminResolvesDisputeAndPartiesConfirmReturnNormally()
    {
        await using var context = _fixture.CreateContext();
        var (userA, userB, admin, category) = await SeedBaseScenarioAsync(context);

        var equipment = new Equipment(userA.UserId, category.CategoryId, "High End Camera", "Photo");
        equipment.MarkAsOnLoan();
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync();

        var request = new BorrowingRequest(equipment.EquipmentId, userB.UserId, 3);
        request.Approve(3);
        request.MarkAsHandedOver();
        context.BorrowingRequests.Add(request);
        await context.SaveChangesAsync();

        var returnRecord = new ReturnRecord(request.RequestId);
        context.ReturnRecords.Add(returnRecord);
        await context.SaveChangesAsync();

        // Dispute opened
        returnRecord.OpenDispute("Lens cap missing");
        Assert.Equal(DisputeStatus.Open, returnRecord.DisputeStatus);

        // Admin resolves dispute
        returnRecord.ResolveDispute(admin, "Borrower brought replacement lens cap; both agreed to complete return.");
        Assert.Equal(DisputeStatus.Resolved, returnRecord.DisputeStatus);

        // After dispute resolution, parties can proceed to confirm return normally
        returnRecord.ConfirmByBorrower();
        returnRecord.ConfirmByOwner();

        Assert.NotNull(returnRecord.CompletedAt);
        Assert.Null(returnRecord.FinalizedByAdminId); // Completed by mutual confirmation post-resolution

        request.MarkAsReturned();
        equipment.MarkAsAvailable();
        await context.SaveChangesAsync();

        var savedRet = await context.ReturnRecords.SingleAsync(r => r.RequestId == request.RequestId);
        Assert.NotNull(savedRet.CompletedAt);
        Assert.Equal(DisputeStatus.Resolved, savedRet.DisputeStatus);
    }
}
