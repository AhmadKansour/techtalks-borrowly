using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Domain.Entities;

namespace Borrowly.Application.Mappings;

public static class BorrowingMapper
{
    public static BorrowingResponse MapToResponse(BorrowingRequest request) => new()
    {
        RequestId = request.RequestId,
        EquipmentId = request.EquipmentId,
        EquipmentTitle = request.Equipment?.Title ?? string.Empty,
        EquipmentAvailabilityStatus = request.Equipment?.AvailabilityStatus.ToString() ?? string.Empty,
        BorrowerId = request.BorrowerId,
        BorrowerName = request.Borrower?.FullName ?? string.Empty,
        OwnerId = request.Equipment?.OwnerId ?? 0,
        OwnerName = request.Equipment?.Owner?.FullName ?? string.Empty,
        Status = request.Status.ToString(),
        RequestedDurationDays = request.RequestedDurationDays,
        ApprovedDurationDays = request.ApprovedDurationDays,
        RequestedAt = request.RequestedAt,
        DecidedAt = request.DecidedAt,
        CancelledAt = request.CancelledAt,
        RowVersion = request.RowVersion ?? Array.Empty<byte>()
    };
}