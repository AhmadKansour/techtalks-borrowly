
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents a borrowing request for an equipment item.
/// Controls the lifecycle of the borrowing process.
/// </summary>
public class BorrowingRequest
{
    public int RequestId { get; private set; }

    public int EquipmentId { get; private set; }

    public int BorrowerId { get; private set; }

    public BorrowingStatus Status { get; private set; }

    public int RequestedDurationDays { get; private set; }

    public int? ApprovedDurationDays { get; private set; }

    public DateTime RequestedAt { get; private set; }

    public DateTime? DecidedAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    // SQL Server rowversion concurrency token
    public byte[] RowVersion { get; set; } = null!;

    public Equipment Equipment { get; private set; } = null!;

    public User Borrower { get; private set; } = null!;

    public HandoverRecord? HandoverRecord { get; private set; }

    public ReturnRecord? ReturnRecord { get; private set; }

    // Required by Entity Framework Core
    protected BorrowingRequest() { }

    public BorrowingRequest(
        int equipmentId,
        int borrowerId,
        int durationDays)
    {
        if (equipmentId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(equipmentId),
                "Equipment ID must be greater than zero.");

        if (borrowerId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(borrowerId),
                "Borrower ID must be greater than zero.");

        if (durationDays <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(durationDays),
                "Requested duration must be greater than zero.");

        EquipmentId = equipmentId;
        BorrowerId = borrowerId;
        RequestedDurationDays = durationDays;

        Status = BorrowingStatus.Pending;
        RequestedAt = DateTime.UtcNow;
    }

    public void Approve(int approvedDays)
    {
        EnsurePending();

        if (approvedDays <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(approvedDays),
                "Approved duration must be greater than zero.");

        ApprovedDurationDays = approvedDays;
        DecidedAt = DateTime.UtcNow;
        Status = BorrowingStatus.Approved;
    }

    public void Reject()
    {
        EnsurePending();

        DecidedAt = DateTime.UtcNow;
        Status = BorrowingStatus.Rejected;
    }
public void Cancel()
{
    if (Status != BorrowingStatus.Pending &&
        Status != BorrowingStatus.Approved)
    {
        throw new InvalidOperationException(
            "Only pending or approved requests can be cancelled.");
    }

    CancelledAt = DateTime.UtcNow;
    Status = BorrowingStatus.Cancelled;
}

    public void MarkAsHandedOver()
    {
        if (Status != BorrowingStatus.Approved)
            throw new InvalidOperationException(
                "Only approved requests can be handed over.");

        Status = BorrowingStatus.HandedOver;
    }

    public void MarkAsReturned()
    {
        if (Status != BorrowingStatus.HandedOver)
            throw new InvalidOperationException(
                "Only handed-over requests can be returned.");

        Status = BorrowingStatus.Returned;
    }

    private void EnsurePending()
    {
        if (Status != BorrowingStatus.Pending)
            throw new InvalidOperationException(
                "Only pending requests can perform this operation.");
    }
}
