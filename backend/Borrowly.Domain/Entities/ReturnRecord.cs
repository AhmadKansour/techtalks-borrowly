
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Tracks equipment returns and disputes between the borrower and owner.
/// </summary>
public class ReturnRecord
{
    public int RequestId { get; private set; }

    public DateTime? BorrowerConfirmedAt { get; private set; }

    public DateTime? OwnerConfirmedAt { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public DisputeStatus DisputeStatus { get; private set; } = DisputeStatus.None;

    public string? DisputeReason { get; private set; }

    public int? ResolvedByAdminId { get; private set; }

    public string? ResolutionNote { get; private set; }

    public DateTime? ResolvedAt { get; private set; }

    public BorrowingRequest BorrowingRequest { get; private set; } = null!;

    public User? ResolvedByAdmin { get; private set; }

    // Required by Entity Framework Core
    protected ReturnRecord() { }

    public ReturnRecord(int requestId)
    {
        if (requestId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(requestId),
                "Request ID must be greater than zero.");

        RequestId = requestId;
    }

    public void ConfirmByBorrower()
    {
        EnsureReturnCanBeConfirmed();

        if (BorrowerConfirmedAt.HasValue)
            throw new InvalidOperationException(
                "Borrower has already confirmed the return.");

        BorrowerConfirmedAt = DateTime.UtcNow;
        CompleteIfBothConfirmed();
    }

    public void ConfirmByOwner()
    {
        EnsureReturnCanBeConfirmed();

        if (OwnerConfirmedAt.HasValue)
            throw new InvalidOperationException(
                "Owner has already confirmed the return.");

        OwnerConfirmedAt = DateTime.UtcNow;
        CompleteIfBothConfirmed();
    }

    public void OpenDispute(string reason)
    {
        if (DisputeStatus != DisputeStatus.None)
            throw new InvalidOperationException(
                "A dispute has already been opened.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "A dispute reason is required.",
                nameof(reason));

        reason = reason.Trim();

        if (reason.Length > 500)
            throw new ArgumentException(
                "Dispute reason cannot exceed 500 characters.",
                nameof(reason));

        DisputeReason = reason;
        DisputeStatus = DisputeStatus.Open;
    }

    public void ResolveDispute(User administrator, string resolutionNote)
    {
        ArgumentNullException.ThrowIfNull(administrator);

        if (administrator.Role != UserRole.Admin)
            throw new InvalidOperationException(
                "Only administrators can resolve disputes.");

        if (DisputeStatus != DisputeStatus.Open)
            throw new InvalidOperationException(
                "Only open disputes can be resolved.");

        if (string.IsNullOrWhiteSpace(resolutionNote))
            throw new ArgumentException(
                "A resolution note is required.",
                nameof(resolutionNote));

        resolutionNote = resolutionNote.Trim();

        if (resolutionNote.Length > 1000)
            throw new ArgumentException(
                "Resolution note cannot exceed 1000 characters.",
                nameof(resolutionNote));

        ResolvedByAdminId = administrator.UserId;
        ResolutionNote = resolutionNote;
        ResolvedAt = DateTime.UtcNow;
        DisputeStatus = DisputeStatus.Resolved;
    }

    private void EnsureReturnCanBeConfirmed()
    {
        if (CompletedAt.HasValue)
            throw new InvalidOperationException(
                "Return has already been completed.");

        if (DisputeStatus == DisputeStatus.Open)
            throw new InvalidOperationException(
                "Return confirmation is blocked while a dispute is open.");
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
