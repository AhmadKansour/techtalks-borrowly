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
        BorrowerHandoverConfirmedAt = request.HandoverRecord?.BorrowerConfirmedAt,
        OwnerHandoverConfirmedAt = request.HandoverRecord?.OwnerConfirmedAt,
        HandoverCompletedAt = request.HandoverRecord?.CompletedAt,
        BorrowerReturnConfirmedAt = request.ReturnRecord?.BorrowerConfirmedAt,
        OwnerReturnConfirmedAt = request.ReturnRecord?.OwnerConfirmedAt,
        ReturnCompletedAt = request.ReturnRecord?.CompletedAt,
        DisputeStatus = request.ReturnRecord?.DisputeStatus.ToString(),
        DisputeReason = request.ReturnRecord?.DisputeReason,
        ResolutionNote = request.ReturnRecord?.ResolutionNote,
        ResolvedAt = request.ReturnRecord?.ResolvedAt,
        FinalizedByAdminId = request.ReturnRecord?.FinalizedByAdminId,
        RowVersion = request.RowVersion ?? Array.Empty<byte>()
    };
}