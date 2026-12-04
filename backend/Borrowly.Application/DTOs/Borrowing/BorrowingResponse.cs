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
    public byte[] RowVersion { get; init; } = Array.Empty<byte>();
}