
using Borrowly.Domain.Entities;

namespace Borrowly.Domain.Tests;

public class HandoverRecordTests
{
    private static HandoverRecord CreateHandover()
    {
        return new HandoverRecord(1);
    }

    [Fact]
    public void Constructor_WithValidRequestId_CreatesRecord()
    {
        var handover = CreateHandover();

        Assert.Equal(1, handover.RequestId);
        Assert.Null(handover.BorrowerConfirmedAt);
        Assert.Null(handover.OwnerConfirmedAt);
        Assert.Null(handover.CompletedAt);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_WithInvalidRequestId_ThrowsException(int requestId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new HandoverRecord(requestId));
    }

    [Fact]
    public void ConfirmByBorrower_RecordsBorrowerConfirmation()
    {
        var handover = CreateHandover();

        handover.ConfirmByBorrower();

        Assert.NotNull(handover.BorrowerConfirmedAt);
        Assert.Null(handover.OwnerConfirmedAt);
        Assert.Null(handover.CompletedAt);
    }

    [Fact]
    public void ConfirmByOwner_RecordsOwnerConfirmation()
    {
        var handover = CreateHandover();

        handover.ConfirmByOwner();

        Assert.NotNull(handover.OwnerConfirmedAt);
        Assert.Null(handover.BorrowerConfirmedAt);
        Assert.Null(handover.CompletedAt);
    }

    [Fact]
    public void ConfirmByBothParties_CompletesHandover()
    {
        var handover = CreateHandover();

        handover.ConfirmByBorrower();
        handover.ConfirmByOwner();

        Assert.NotNull(handover.BorrowerConfirmedAt);
        Assert.NotNull(handover.OwnerConfirmedAt);
        Assert.NotNull(handover.CompletedAt);
    }

    [Fact]
    public void ConfirmByBorrowerTwice_ThrowsException()
    {
        var handover = CreateHandover();

        handover.ConfirmByBorrower();

        Assert.Throws<InvalidOperationException>(
            () => handover.ConfirmByBorrower());
    }

    [Fact]
    public void ConfirmByOwnerTwice_ThrowsException()
    {
        var handover = CreateHandover();

        handover.ConfirmByOwner();

        Assert.Throws<InvalidOperationException>(
            () => handover.ConfirmByOwner());
    }

    [Fact]
    public void ConfirmByBorrowerAfterCompletion_ThrowsException()
    {
        var handover = CreateHandover();

        handover.ConfirmByBorrower();
        handover.ConfirmByOwner();

        Assert.Throws<InvalidOperationException>(
            () => handover.ConfirmByBorrower());
    }

    [Fact]
    public void ConfirmByOwnerAfterCompletion_ThrowsException()
    {
        var handover = CreateHandover();

        handover.ConfirmByBorrower();
        handover.ConfirmByOwner();

        Assert.Throws<InvalidOperationException>(
            () => handover.ConfirmByOwner());
    }

    [Fact]
    public void Confirmations_CanOccurInEitherOrder()
    {
        var handover = CreateHandover();

        handover.ConfirmByOwner();
        handover.ConfirmByBorrower();

        Assert.NotNull(handover.CompletedAt);
    }
}
