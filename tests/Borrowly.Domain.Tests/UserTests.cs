
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Tests;

public class UserTests
{
    private static User CreateStudent(
        string email = "student@example.com",
        string phone = "+961 70 123 456")
    {
        return new User(
            "Test Student",
            email,
            "hashed-password",
            phone,
            UserRole.Student);
    }

    private static User CreateAdmin()
    {
        return new User(
            "Admin User",
            "admin@example.com",
            "hashed-admin-password",
            "96171111222",
            UserRole.Admin);
    }

    [Fact]
    public void Constructor_WithValidData_CreatesActiveUser()
    {
        var user = CreateStudent();

        Assert.Equal("Test Student", user.FullName);
        Assert.Equal("student@example.com", user.Email);
        Assert.Equal("96170123456", user.PhoneNumber);
        Assert.Equal(UserRole.Student, user.Role);
        Assert.False(user.IsSuspended);
        Assert.True(user.CreatedAt > DateTime.MinValue);
    }

    [Fact]
    public void Constructor_NormalizesEmailToLowercase()
    {
        var user = CreateStudent("STUDENT@EXAMPLE.COM");

        Assert.Equal("student@example.com", user.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid-email")]
    [InlineData("student@")]
    public void Constructor_WithInvalidEmail_ThrowsException(string email)
    {
        Assert.Throws<ArgumentException>(
            () => CreateStudent(email));
    }

    [Fact]
    public void Constructor_WithInvalidPhoneNumber_ThrowsException()
    {
        Assert.Throws<ArgumentException>(
            () => CreateStudent(phone: "123"));
    }

    [Fact]
    public void Suspend_ByAdmin_SuspendsStudent()
    {
        var student = CreateStudent();
        var admin = CreateAdmin();

        student.Suspend(admin, "Policy violation");

        Assert.True(student.IsSuspended);
        Assert.Equal("Policy violation", student.SuspensionReason);
        Assert.Equal(admin.UserId, student.SuspendedByUserId);
        Assert.NotNull(student.SuspendedAt);
        Assert.NotNull(student.UpdatedAt);
    }

    [Fact]
    public void Suspend_ByStudent_ThrowsException()
    {
        var student = CreateStudent();
        var anotherStudent = CreateStudent("another@example.com");

        Assert.Throws<InvalidOperationException>(
            () => student.Suspend(anotherStudent, "Policy violation"));
    }

    [Fact]
    public void Suspend_AdminAccount_ThrowsException()
    {
        var admin = CreateAdmin();
        var anotherAdmin = CreateAdmin();

        Assert.Throws<InvalidOperationException>(
            () => admin.Suspend(anotherAdmin, "Policy violation"));
    }

    [Fact]
    public void Suspend_WithoutReason_ThrowsException()
    {
        var student = CreateStudent();
        var admin = CreateAdmin();

        Assert.Throws<ArgumentException>(
            () => student.Suspend(admin, " "));
    }

    [Fact]
    public void Suspend_WhenAlreadySuspended_ThrowsException()
    {
        var student = CreateStudent();
        var admin = CreateAdmin();

        student.Suspend(admin, "First reason");

        Assert.Throws<InvalidOperationException>(
            () => student.Suspend(admin, "Second reason"));
    }

    [Fact]
    public void Reactivate_WhenSuspended_ReactivatesUser()
    {
        var student = CreateStudent();
        var admin = CreateAdmin();

        student.Suspend(admin, "Policy violation");
        student.Reactivate();

        Assert.False(student.IsSuspended);
        Assert.Null(student.SuspensionReason);
        Assert.Null(student.SuspendedAt);
        Assert.Null(student.SuspendedByUserId);
        Assert.NotNull(student.UpdatedAt);
    }

    [Fact]
    public void Reactivate_WhenNotSuspended_ThrowsException()
    {
        var student = CreateStudent();

        Assert.Throws<InvalidOperationException>(
            () => student.Reactivate());
    }
}
