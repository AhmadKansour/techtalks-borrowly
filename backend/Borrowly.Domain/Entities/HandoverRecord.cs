
namespace Borrowly.Domain.Entities;

/// <summary>
/// Tracks the equipment handover process between the owner and borrower.
/// Handover is completed only after both parties confirm.
/// </summary>
public class HandoverRecord
{
    public int RequestId { get; private set; }

    public DateTime? BorrowerConfirmedAt { get; private set; }

    public DateTime? OwnerConfirmedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public BorrowingRequest BorrowingRequest { get; private set; } = null!;

    // Required by Entity Framework Core
    protected HandoverRecord() { }

    public HandoverRecord(int requestId)
    {
        if (requestId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(requestId),
                "Request ID must be greater than zero.");

        RequestId = requestId;
    }

    public void ConfirmByBorrower()
    {
        if (CompletedAt.HasValue)
            throw new InvalidOperationException(
                "Handover has already been completed.");

        if (BorrowerConfirmedAt.HasValue)
            throw new InvalidOperationException(
                "Borrower has already confirmed the handover.");

        BorrowerConfirmedAt = DateTime.UtcNow;

        CompleteIfBothConfirmed();
    }

    public void ConfirmByOwner()
    {
        if (CompletedAt.HasValue)
            throw new InvalidOperationException(
                "Handover has already been completed.");

        if (OwnerConfirmedAt.HasValue)
            throw new InvalidOperationException(
                "Owner has already confirmed the handover.");

        OwnerConfirmedAt = DateTime.UtcNow;

        CompleteIfBothConfirmed();
    }

    private void CompleteIfBothConfirmed()
    {
        if (BorrowerConfirmedAt.HasValue &&
            OwnerConfirmedAt.HasValue)
        {
            CompletedAt = DateTime.UtcNow;
        }
    }
}
