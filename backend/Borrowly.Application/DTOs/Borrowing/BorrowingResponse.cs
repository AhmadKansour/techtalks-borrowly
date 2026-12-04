namespace Borrowly.Application.DTOs.Borrowing;

public sealed class BorrowingResponse
{
    public int RequestId { get; init; }
    public int EquipmentId { get; init; }
    public string EquipmentTitle { get; init; } = string.Empty;
    public string EquipmentAvailabilityStatus { get; init; } = string.Empty;
    public int BorrowerId { get; init; }
    public string BorrowerName { get; init; } = string.Empty;
    public int OwnerId { get; init; }
    public string OwnerName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int RequestedDurationDays { get; init; }
    public int? ApprovedDurationDays { get; init; }
    public DateTime RequestedAt { get; init; }
    public DateTime? DecidedAt { get; init; }
    public DateTime? CancelledAt { get; init; }
    public DateTime? BorrowerHandoverConfirmedAt { get; init; }
    public DateTime? OwnerHandoverConfirmedAt { get; init; }
    public DateTime? HandoverCompletedAt { get; init; }
    public DateTime? BorrowerReturnConfirmedAt { get; init; }
    public DateTime? OwnerReturnConfirmedAt { get; init; }
    public DateTime? ReturnCompletedAt { get; init; }
    public string? DisputeStatus { get; init; }
    public string? DisputeReason { get; init; }
    public string? ResolutionNote { get; init; }
    public DateTime? ResolvedAt { get; init; }
    public int? FinalizedByAdminId { get; init; }
    public byte[] RowVersion { get; init; } = Array.Empty<byte>();
}