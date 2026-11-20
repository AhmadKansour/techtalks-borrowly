
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Tests;

public class ReturnRecordTests
{
    private static ReturnRecord CreateReturnRecord()
    {
        return new ReturnRecord(1);
    }

    private static User CreateAdmin()
    {
        return new User(
            "Admin User",
            "admin@example.com",
            "hashed-password",
            "96171111222",
            UserRole.Admin);
    }

    private static User CreateStudent()
    {
        return new User(
            "Student User",
            "student@example.com",
            "hashed-password",
            "96170123456",
            UserRole.Student);
    }

    [Fact]
    public void Constructor_WithValidRequestId_CreatesRecord()
    {
        var record = CreateReturnRecord();

        Assert.Equal(1, record.RequestId);
        Assert.Null(record.BorrowerConfirmedAt);
        Assert.Null(record.OwnerConfirmedAt);
        Assert.Null(record.CompletedAt);
        Assert.Equal(DisputeStatus.None, record.DisputeStatus);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidRequestId_ThrowsException(int requestId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ReturnRecord(requestId));
    }

    [Fact]
    public void ConfirmByBorrower_RecordsConfirmation()
    {
        var record = CreateReturnRecord();

        record.ConfirmByBorrower();

        Assert.NotNull(record.BorrowerConfirmedAt);
        Assert.Null(record.OwnerConfirmedAt);
        Assert.Null(record.CompletedAt);
    }

    [Fact]
    public void ConfirmByOwner_RecordsConfirmation()
    {
        var record = CreateReturnRecord();

        record.ConfirmByOwner();

        Assert.NotNull(record.OwnerConfirmedAt);
        Assert.Null(record.BorrowerConfirmedAt);
        Assert.Null(record.CompletedAt);
    }

    [Fact]
    public void ConfirmByBothParties_CompletesReturn()
    {
        var record = CreateReturnRecord();

        record.ConfirmByBorrower();
        record.ConfirmByOwner();

        Assert.NotNull(record.BorrowerConfirmedAt);
        Assert.NotNull(record.OwnerConfirmedAt);
        Assert.NotNull(record.CompletedAt);
    }

    [Fact]
    public void ConfirmByBorrowerTwice_ThrowsException()
    {
        var record = CreateReturnRecord();

        record.ConfirmByBorrower();

        Assert.Throws<InvalidOperationException>(
            () => record.ConfirmByBorrower());
    }

    [Fact]
    public void ConfirmByOwnerTwice_ThrowsException()
    {
        var record = CreateReturnRecord();

        record.ConfirmByOwner();

        Assert.Throws<InvalidOperationException>(
            () => record.ConfirmByOwner());
    }

    [Fact]
    public void ConfirmAfterCompletedReturn_ThrowsException()
    {
        var record = CreateReturnRecord();

        record.ConfirmByBorrower();
        record.ConfirmByOwner();

        Assert.Throws<InvalidOperationException>(
            () => record.ConfirmByBorrower());
    }

    [Fact]
    public void OpenDispute_WithValidReason_OpensDispute()
    {
        var record = CreateReturnRecord();

        record.OpenDispute("Equipment was returned damaged.");

        Assert.Equal(DisputeStatus.Open, record.DisputeStatus);
        Assert.Equal(
            "Equipment was returned damaged.",
            record.DisputeReason);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void OpenDispute_WithoutReason_ThrowsException(string reason)
    {
        var record = CreateReturnRecord();

        Assert.Throws<ArgumentException>(
            () => record.OpenDispute(reason));
    }

    [Fact]
    public void OpenDispute_WithReasonLongerThan2000Characters_ThrowsException()
    {
        var record = CreateReturnRecord();
        var reason = new string('A', 2001);

        Assert.Throws<ArgumentException>(
            () => record.OpenDispute(reason));
    }

    [Fact]
    public void OpenDispute_WhenDisputeAlreadyOpened_ThrowsException()
    {
        var record = CreateReturnRecord();

        record.OpenDispute("First dispute");

        Assert.Throws<InvalidOperationException>(
            () => record.OpenDispute("Second dispute"));
    }

    [Fact]
    public void ConfirmReturn_WhenDisputeIsOpen_ThrowsException()
    {
        var record = CreateReturnRecord();

        record.OpenDispute("Equipment is damaged.");

        Assert.Throws<InvalidOperationException>(
            () => record.ConfirmByBorrower());

        Assert.Throws<InvalidOperationException>(
            () => record.ConfirmByOwner());
    }

    [Fact]
    public void ResolveDispute_ByAdmin_ResolvesDispute()
    {
        var record = CreateReturnRecord();
        var admin = CreateAdmin();

        record.OpenDispute("Equipment is damaged.");
        record.ResolveDispute(admin, "Dispute reviewed and resolved.");

        Assert.Equal(DisputeStatus.Resolved, record.DisputeStatus);
        Assert.Equal(
            "Dispute reviewed and resolved.",
            record.ResolutionNote);
        Assert.Equal(admin.UserId, record.ResolvedByAdminId);
        Assert.NotNull(record.ResolvedAt);
    }

    [Fact]
    public void ResolveDispute_ByStudent_ThrowsException()
    {
        var record = CreateReturnRecord();
        var student = CreateStudent();

        record.OpenDispute("Equipment is damaged.");

        Assert.Throws<InvalidOperationException>(
            () => record.ResolveDispute(
                student,
                "Resolution note"));
    }

    [Fact]
    public void ResolveDispute_WithoutOpenDispute_ThrowsException()
    {
        var record = CreateReturnRecord();
        var admin = CreateAdmin();

        Assert.Throws<InvalidOperationException>(
            () => record.ResolveDispute(
                admin,
                "Resolution note"));
    }

    [Fact]
    public void ResolveDispute_WithoutResolutionNote_ThrowsException()
    {
        var record = CreateReturnRecord();
        var admin = CreateAdmin();

        record.OpenDispute("Equipment is damaged.");

        Assert.Throws<ArgumentException>(
            () => record.ResolveDispute(admin, " "));
    }

    [Fact]
    public void ResolveDispute_WithNoteLongerThan2000Characters_ThrowsException()
    {
        var record = CreateReturnRecord();
        var admin = CreateAdmin();

        record.OpenDispute("Equipment is damaged.");

        var note = new string('A', 2001);

        Assert.Throws<ArgumentException>(
            () => record.ResolveDispute(admin, note));
    }

    [Fact]
    public void ConfirmReturn_AfterDisputeResolved_AllowsCompletion()
    {
        var record = CreateReturnRecord();
        var admin = CreateAdmin();

        record.OpenDispute("Equipment is damaged.");
        record.ResolveDispute(admin, "Dispute resolved.");

        record.ConfirmByBorrower();
        record.ConfirmByOwner();

        Assert.Equal(DisputeStatus.Resolved, record.DisputeStatus);
        Assert.NotNull(record.CompletedAt);
    }
}
