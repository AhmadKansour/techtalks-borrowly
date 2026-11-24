using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Tests;

public class UserAuthSecurityTests
{
    private static User CreateStudent(string email = "student@example.com", string phone = "96170123456") =>
        new("Student User", email, "hashed-password", phone, UserRole.Student);

    private static User CreateAdmin(string email = "admin@example.com", string phone = "96171111222") =>
        new("Admin User", email, "hashed-admin", phone, UserRole.Admin);

    [Fact]
    public void Constructor_InitializesSecurityDefaults()
    {
        var user = CreateStudent();

        Assert.False(user.IsEmailVerified);
        Assert.Null(user.EmailVerifiedAt);
        Assert.False(string.IsNullOrWhiteSpace(user.SecurityStamp));
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockoutEnd);
        Assert.False(user.IsDeleted);
        Assert.Null(user.DeletedAt);
    }

    [Fact]
    public void UpdateProfile_UpdatesNamePhoneAndUpdatedAt()
    {
        var user = CreateStudent();
        var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);

        user.UpdateProfile("  Updated Student  ", "+961 76 555 444", now);

        Assert.Equal("Updated Student", user.FullName);
        Assert.Equal("96176555444", user.PhoneNumber);
        Assert.Equal(now, user.UpdatedAt);
    }

    [Fact]
    public void ChangePassword_UpdatesHashAndRotatesSecurityStamp()
    {
        var user = CreateStudent();
        var initialStamp = user.SecurityStamp;
        var now = new DateTime(2026, 11, 24, 12, 5, 0, DateTimeKind.Utc);

        user.ChangePassword("new-secure-hash", now);

        Assert.Equal("new-secure-hash", user.PasswordHash);
        Assert.NotEqual(initialStamp, user.SecurityStamp);
        Assert.Equal(now, user.UpdatedAt);
    }

    [Fact]
    public void MarkEmailVerified_SetsVerificationTimestampOnce()
    {
        var user = CreateStudent();
        var first = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
        var second = first.AddMinutes(10);

        user.MarkEmailVerified(first);
        user.MarkEmailVerified(second);

        Assert.True(user.IsEmailVerified);
        Assert.Equal(first, user.EmailVerifiedAt);
    }

    [Fact]
    public void RecordFailedLogin_LocksAccountAtThreshold_AndResetClearsLockout()
    {
        var user = CreateStudent();
        var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);

        user.RecordFailedLogin(3, TimeSpan.FromMinutes(15), now);
        user.RecordFailedLogin(3, TimeSpan.FromMinutes(15), now);
        Assert.False(user.IsLockedOut(now));

        user.RecordFailedLogin(3, TimeSpan.FromMinutes(15), now);
        Assert.True(user.IsLockedOut(now.AddMinutes(5)));
        Assert.False(user.IsLockedOut(now.AddMinutes(16)));

        user.ResetLoginFailures(now.AddMinutes(1));
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(user.LockoutEnd);
    }

    [Fact]
    public void UpdateRole_ByAdmin_ChangesRoleAndRotatesSecurityStamp()
    {
        var student = CreateStudent();
        var admin = CreateAdmin();
        var stampBefore = student.SecurityStamp;
        var now = DateTime.UtcNow;

        student.UpdateRole(UserRole.Admin, admin, now);

        Assert.Equal(UserRole.Admin, student.Role);
        Assert.NotEqual(stampBefore, student.SecurityStamp);
    }

    [Fact]
    public void UpdateRole_ByStudent_ThrowsInvalidOperationException()
    {
        var target = CreateStudent();
        var actingStudent = CreateStudent("other@example.com", "96170999888");

        Assert.Throws<InvalidOperationException>(
            () => target.UpdateRole(UserRole.Admin, actingStudent, DateTime.UtcNow));
    }

    [Fact]
    public void SoftDelete_ByAdmin_MarksStudentDeletedAndRotatesStamp()
    {
        var student = CreateStudent();
        var admin = CreateAdmin();
        var stampBefore = student.SecurityStamp;
        var now = DateTime.UtcNow;

        student.SoftDelete(admin, now);

        Assert.True(student.IsDeleted);
        Assert.Equal(now, student.DeletedAt);
        Assert.NotEqual(stampBefore, student.SecurityStamp);
        Assert.Throws<InvalidOperationException>(() => student.UpdateProfile("X", "96170123456", now));
    }

    [Fact]
    public void CreateExternalUser_CreatesVerifiedStudentWithoutPasswordOrPhone()
    {
        var now = new DateTime(2026, 11, 24, 15, 0, 0, DateTimeKind.Utc);
        var user = User.CreateExternalUser("Google User", "GOOGLE.USER@GMAIL.COM", AuthProvider.Google, "sub-123", now);

        Assert.Equal(AuthProvider.Google, user.AuthProvider);
        Assert.Equal("sub-123", user.ExternalProviderId);
        Assert.Equal("google.user@gmail.com", user.Email);
        Assert.Equal(UserRole.Student, user.Role);
        Assert.True(user.IsEmailVerified);
        Assert.False(user.HasPassword);
        Assert.Null(user.PhoneNumber);
    }
}
