
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Tests;

public class BorrowingRequestTests
{
    [Fact]
    public void Constructor_WithValidData_CreatesPendingRequest()
    {
        var request = new BorrowingRequest(1, 2, 7);

        Assert.Equal(1, request.EquipmentId);
        Assert.Equal(2, request.BorrowerId);
        Assert.Equal(7, request.RequestedDurationDays);
        Assert.Equal(BorrowingStatus.Pending, request.Status);
        Assert.Null(request.ApprovedDurationDays);
        Assert.Null(request.DecidedAt);
        Assert.Null(request.CancelledAt);
    }

    [Theory]
    [InlineData(0, 2, 7)]
    [InlineData(-1, 2, 7)]
    [InlineData(1, 0, 7)]
    [InlineData(1, -1, 7)]
    [InlineData(1, 2, 0)]
    [InlineData(1, 2, -5)]
    public void Constructor_WithInvalidData_ThrowsException(
        int equipmentId,
        int borrowerId,
        int durationDays)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new BorrowingRequest(
                equipmentId,
                borrowerId,
                durationDays));
    }

    [Fact]
    public void Approve_WithValidDuration_ChangesStatusToApproved()
    {
        var request = new BorrowingRequest(1, 2, 7);

        request.Approve(5);

        Assert.Equal(BorrowingStatus.Approved, request.Status);
        Assert.Equal(5, request.ApprovedDurationDays);
        Assert.NotNull(request.DecidedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Approve_WithInvalidDuration_ThrowsException(int days)
    {
        var request = new BorrowingRequest(1, 2, 7);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => request.Approve(days));

        Assert.Equal(BorrowingStatus.Pending, request.Status);
    }

    [Fact]
    public void Reject_WhenPending_ChangesStatusToRejected()
    {
        var request = new BorrowingRequest(1, 2, 7);

        request.Reject();

        Assert.Equal(BorrowingStatus.Rejected, request.Status);
        Assert.NotNull(request.DecidedAt);
    }

    [Fact]
    public void Cancel_WhenPending_ChangesStatusToCancelled()
    {
        var request = new BorrowingRequest(1, 2, 7);

        request.Cancel();

        Assert.Equal(BorrowingStatus.Cancelled, request.Status);
        Assert.NotNull(request.CancelledAt);
    }

    [Fact]
    public void Cancel_WhenApproved_ChangesStatusToCancelled()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Approve(5);

        request.Cancel();

        Assert.Equal(BorrowingStatus.Cancelled, request.Status);
        Assert.NotNull(request.CancelledAt);
    }

    [Fact]
    public void Cancel_WhenHandedOver_ThrowsException()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Approve(5);
        request.MarkAsHandedOver();

        Assert.Throws<InvalidOperationException>(
            () => request.Cancel());

        Assert.Equal(BorrowingStatus.HandedOver, request.Status);
        Assert.Null(request.CancelledAt);
    }

    [Fact]
    public void Cancel_WhenRejected_ThrowsException()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Reject();

        Assert.Throws<InvalidOperationException>(
            () => request.Cancel());

        Assert.Equal(BorrowingStatus.Rejected, request.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ThrowsException()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Cancel();

        Assert.Throws<InvalidOperationException>(
            () => request.Cancel());

        Assert.Equal(BorrowingStatus.Cancelled, request.Status);
    }

    [Fact]
    public void Approve_WhenAlreadyApproved_ThrowsException()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Approve(5);

        Assert.Throws<InvalidOperationException>(
            () => request.Approve(3));
    }

    [Fact]
    public void MarkAsHandedOver_BeforeApproval_ThrowsException()
    {
        var request = new BorrowingRequest(1, 2, 7);

        Assert.Throws<InvalidOperationException>(
            () => request.MarkAsHandedOver());
    }

    [Fact]
    public void MarkAsHandedOver_AfterApproval_ChangesStatus()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Approve(5);

        request.MarkAsHandedOver();

        Assert.Equal(BorrowingStatus.HandedOver, request.Status);
    }

    [Fact]
    public void MarkAsReturned_BeforeHandover_ThrowsException()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Approve(5);

        Assert.Throws<InvalidOperationException>(
            () => request.MarkAsReturned());
    }

    [Fact]
    public void MarkAsReturned_AfterHandover_ChangesStatus()
    {
        var request = new BorrowingRequest(1, 2, 7);
        request.Approve(5);
        request.MarkAsHandedOver();

        request.MarkAsReturned();

        Assert.Equal(BorrowingStatus.Returned, request.Status);
    }
}
