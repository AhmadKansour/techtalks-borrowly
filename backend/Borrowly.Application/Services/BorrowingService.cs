using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.Mappings;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Services;

public sealed class BorrowingService : IBorrowingService
{
    private const int MaxDurationDays = 90;

    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IEquipmentRepository _equipmentRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService? _notificationService;

    public BorrowingService(
        IBorrowingRepository borrowingRepository,
        IEquipmentRepository equipmentRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        INotificationService? notificationService = null)
    {
        _borrowingRepository = borrowingRepository;
        _equipmentRepository = equipmentRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<BorrowingResponse> CreateAsync(
        int borrowerId,
        CreateBorrowingRequest request,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(borrowerId, ct);

        if (request.DurationDays < 1 || request.DurationDays > MaxDurationDays)
        {
            throw new DomainValidationException(
                $"Duration must be between 1 and {MaxDurationDays} days.",
                "INVALID_BORROWING_DURATION");
        }

        var equipment = await _equipmentRepository
            .GetVisibleByIdAsync(request.EquipmentId, ct)
            ?? throw new ResourceNotFoundException(
                $"Equipment with ID {request.EquipmentId} was not found.",
                "EQUIPMENT_NOT_FOUND");

        if (equipment.OwnerId == borrowerId)
        {
            throw new DomainValidationException(
                "You cannot borrow your own equipment.",
                "CANNOT_BORROW_OWN_EQUIPMENT");
        }

        if (equipment.AvailabilityStatus != AvailabilityStatus.Available)
        {
            throw new ConflictException(
                "This equipment is currently unavailable for borrowing.",
                "EQUIPMENT_UNAVAILABLE");
        }

        if (await _borrowingRepository.HasActiveBorrowingAsync(equipment.EquipmentId, ct))
        {
            throw new ConflictException(
                "This equipment already has an active borrowing.",
                "EQUIPMENT_HAS_ACTIVE_BORROWING");
        }

        var outgoing = await _borrowingRepository.GetOutgoingAsync(borrowerId, ct);
        if (outgoing.Any(r =>
                r.EquipmentId == equipment.EquipmentId
                && r.Status == BorrowingStatus.Pending))
        {
            throw new ConflictException(
                "You already have a pending request for this equipment.",
                "DUPLICATE_PENDING_REQUEST");
        }

        var borrowing = new BorrowingRequest(
            equipment.EquipmentId, borrowerId, request.DurationDays);

        await _borrowingRepository.AddAsync(borrowing, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var created = await _borrowingRepository
            .GetByIdAsync(borrowing.RequestId, ct)
            ?? throw new InvalidOperationException(
                "Created borrowing request could not be reloaded.");

        await NotifySafeAsync(
            created.Equipment.OwnerId,
            NotificationType.BorrowingRequested,
            "New Borrowing Request",
            $"{created.Borrower.FullName} requested to borrow '{created.Equipment.Title}' for {created.RequestedDurationDays} day(s).",
            "BorrowingRequest",
            created.RequestId,
            borrowerId,
            ct);

        return BorrowingMapper.MapToResponse(created);
    }

    public async Task<IReadOnlyList<BorrowingResponse>> GetOutgoingAsync(
        int borrowerId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(borrowerId, ct);
        var requests = await _borrowingRepository.GetOutgoingAsync(borrowerId, ct);
        return requests.Select(BorrowingMapper.MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<BorrowingResponse>> GetIncomingAsync(
        int ownerId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(ownerId, ct);
        var requests = await _borrowingRepository.GetIncomingAsync(ownerId, ct);
        return requests.Select(BorrowingMapper.MapToResponse).ToList();
    }

    public async Task<BorrowingResponse> ApproveAsync(
        int ownerId,
        int requestId,
        ApproveBorrowingRequest request,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(ownerId, ct);

        if (request.ApprovedDurationDays < 1
            || request.ApprovedDurationDays > MaxDurationDays)
        {
            throw new DomainValidationException(
                $"Approved duration must be between 1 and {MaxDurationDays} days.",
                "INVALID_APPROVED_DURATION");
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        if (borrowing.Equipment.OwnerId != ownerId)
        {
            throw new ForbiddenAccessException(
                "Only the equipment owner can approve this request.",
                "BORROWING_NOT_OWNER");
        }

        if (borrowing.Status != BorrowingStatus.Pending)
        {
            throw new ConflictException(
                "Only pending requests can be approved.",
                "BORROWING_NOT_PENDING");
        }

        if (borrowing.Equipment.IsRemoved
            || borrowing.Equipment.AvailabilityStatus != AvailabilityStatus.Available)
        {
            throw new ConflictException(
                "This equipment is currently unavailable for borrowing.",
                "EQUIPMENT_UNAVAILABLE");
        }

        await _borrowingRepository.ApproveAsync(
            borrowing, request.ApprovedDurationDays, ct);

        await NotifySafeAsync(
            borrowing.BorrowerId,
            NotificationType.BorrowingApproved,
            "Borrowing Request Approved",
            $"Your request for '{borrowing.Equipment.Title}' was approved for {request.ApprovedDurationDays} day(s). Confirm handover when you pick up the item.",
            "BorrowingRequest",
            borrowing.RequestId,
            ownerId,
            ct);

        return BorrowingMapper.MapToResponse(borrowing);
    }

    public async Task<BorrowingResponse> RejectAsync(
        int ownerId,
        int requestId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(ownerId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        if (borrowing.Equipment.OwnerId != ownerId)
        {
            throw new ForbiddenAccessException(
                "Only the equipment owner can reject this request.",
                "BORROWING_NOT_OWNER");
        }

        if (borrowing.Status != BorrowingStatus.Pending)
        {
            throw new ConflictException(
                "Only pending requests can be rejected.",
                "BORROWING_NOT_PENDING");
        }

        await _borrowingRepository.RejectAsync(borrowing, ct);

        await NotifySafeAsync(
            borrowing.BorrowerId,
            NotificationType.BorrowingRejected,
            "Borrowing Request Rejected",
            $"Your request for '{borrowing.Equipment.Title}' was declined by the owner.",
            "BorrowingRequest",
            borrowing.RequestId,
            ownerId,
            ct);

        return BorrowingMapper.MapToResponse(borrowing);
    }

    public async Task<BorrowingResponse> CancelAsync(
        int borrowerId,
        int requestId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(borrowerId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        if (borrowing.BorrowerId != borrowerId)
        {
            throw new ForbiddenAccessException(
                "Only the borrower can cancel this request.",
                "BORROWING_NOT_BORROWER");
        }

        if (borrowing.Status != BorrowingStatus.Pending
            && borrowing.Status != BorrowingStatus.Approved)
        {
            throw new ConflictException(
                "Only pending or approved requests can be cancelled.",
                "BORROWING_NOT_CANCELLABLE");
        }

        await _borrowingRepository.CancelAsync(borrowing, ct);

        await NotifySafeAsync(
            borrowing.Equipment.OwnerId,
            NotificationType.BorrowingCancelled,
            "Borrowing Request Cancelled",
            $"{borrowing.Borrower.FullName} cancelled the borrowing request for '{borrowing.Equipment.Title}'.",
            "BorrowingRequest",
            borrowing.RequestId,
            borrowerId,
            ct);

        return BorrowingMapper.MapToResponse(borrowing);
    }

    public async Task<BorrowingResponse> ConfirmHandoverAsync(
        int userId,
        int requestId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(userId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var isBorrower = borrowing.BorrowerId == userId;
        var isOwner = borrowing.Equipment.OwnerId == userId;

        if (!isBorrower && !isOwner)
        {
            throw new ForbiddenAccessException(
                "Only the borrower or equipment owner can confirm handover.",
                "BORROWING_NOT_PARTICIPANT");
        }

        if (borrowing.Status != BorrowingStatus.Approved)
        {
            throw new ConflictException(
                "Handover can only be confirmed for approved borrowing requests.",
                "BORROWING_NOT_APPROVED");
        }

        var handover = borrowing.HandoverRecord;
        if (handover is null)
        {
            handover = new HandoverRecord(borrowing.RequestId);
            await _borrowingRepository.AddHandoverRecordAsync(handover, ct);
        }

        try
        {
            if (isBorrower)
            {
                handover.ConfirmByBorrower();
            }
            else
            {
                handover.ConfirmByOwner();
            }
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, "HANDOVER_ALREADY_CONFIRMED");
        }

        if (handover.CompletedAt.HasValue)
        {
            borrowing.MarkAsHandedOver();
            if (borrowing.Equipment.AvailabilityStatus == AvailabilityStatus.Available)
            {
                borrowing.Equipment.MarkAsOnLoan();
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);

        var updated = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var otherPartyId = isBorrower ? updated.Equipment.OwnerId : updated.BorrowerId;
        var handoverMsg = updated.HandoverRecord?.CompletedAt.HasValue == true
            ? $"Handover for '{updated.Equipment.Title}' is complete. The equipment is now on loan."
            : $"The {(isBorrower ? "borrower" : "owner")} confirmed handover for '{updated.Equipment.Title}'. Please confirm on your side.";

        await NotifySafeAsync(
            otherPartyId,
            NotificationType.HandoverConfirmed,
            updated.HandoverRecord?.CompletedAt.HasValue == true ? "Handover Completed" : "Handover Confirmed",
            handoverMsg,
            "BorrowingRequest",
            updated.RequestId,
            userId,
            ct);

        if (updated.HandoverRecord?.CompletedAt.HasValue == true)
        {
            await NotifySafeAsync(
                userId,
                NotificationType.HandoverConfirmed,
                "Handover Completed",
                $"Handover for '{updated.Equipment.Title}' is complete. The equipment is now on loan.",
                "BorrowingRequest",
                updated.RequestId,
                null,
                ct);
        }

        return BorrowingMapper.MapToResponse(updated);
    }

    public async Task<BorrowingResponse> ConfirmReturnAsync(
        int userId,
        int requestId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(userId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var isBorrower = borrowing.BorrowerId == userId;
        var isOwner = borrowing.Equipment.OwnerId == userId;

        if (!isBorrower && !isOwner)
        {
            throw new ForbiddenAccessException(
                "Only the borrower or equipment owner can confirm return.",
                "BORROWING_NOT_PARTICIPANT");
        }

        if (borrowing.Status != BorrowingStatus.HandedOver)
        {
            throw new ConflictException(
                "Return can only be confirmed for handed-over borrowing requests.",
                "BORROWING_NOT_HANDED_OVER");
        }

        var returnRecord = borrowing.ReturnRecord;
        if (returnRecord is null)
        {
            returnRecord = new ReturnRecord(borrowing.RequestId);
            await _borrowingRepository.AddReturnRecordAsync(returnRecord, ct);
        }

        try
        {
            if (isBorrower)
            {
                returnRecord.ConfirmByBorrower();
            }
            else
            {
                returnRecord.ConfirmByOwner();
            }
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, "RETURN_CONFIRMATION_BLOCKED");
        }

        if (returnRecord.CompletedAt.HasValue)
        {
            borrowing.MarkAsReturned();
            if (!borrowing.Equipment.IsRemoved
                && borrowing.Equipment.AvailabilityStatus == AvailabilityStatus.OnLoan)
            {
                borrowing.Equipment.MarkAsAvailable();
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);

        var updated = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var otherPartyId = isBorrower ? updated.Equipment.OwnerId : updated.BorrowerId;
        var returnMsg = updated.ReturnRecord?.CompletedAt.HasValue == true
            ? $"Return for '{updated.Equipment.Title}' is complete. The equipment is now available."
            : $"The {(isBorrower ? "borrower" : "owner")} confirmed return for '{updated.Equipment.Title}'. Please confirm on your side.";

        await NotifySafeAsync(
            otherPartyId,
            NotificationType.ReturnConfirmed,
            updated.ReturnRecord?.CompletedAt.HasValue == true ? "Return Completed" : "Return Confirmed",
            returnMsg,
            "BorrowingRequest",
            updated.RequestId,
            userId,
            ct);

        if (updated.ReturnRecord?.CompletedAt.HasValue == true)
        {
            await NotifySafeAsync(
                userId,
                NotificationType.ReturnConfirmed,
                "Return Completed",
                $"Return for '{updated.Equipment.Title}' is complete. The equipment is now available.",
                "BorrowingRequest",
                updated.RequestId,
                null,
                ct);
        }

        return BorrowingMapper.MapToResponse(updated);
    }

    public async Task<BorrowingResponse> OpenDisputeAsync(
        int userId,
        int requestId,
        OpenDisputeRequest request,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(userId, ct);

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
        {
            throw new DomainValidationException(
                "Dispute reason is required and cannot exceed 500 characters.",
                "INVALID_DISPUTE_REASON");
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var isBorrower = borrowing.BorrowerId == userId;
        var isOwner = borrowing.Equipment.OwnerId == userId;

        if (!isBorrower && !isOwner)
        {
            throw new ForbiddenAccessException(
                "Only the borrower or equipment owner can open a dispute.",
                "BORROWING_NOT_PARTICIPANT");
        }

        if (borrowing.Status != BorrowingStatus.HandedOver)
        {
            throw new ConflictException(
                "Disputes can only be opened while equipment is handed over.",
                "BORROWING_NOT_HANDED_OVER");
        }

        var returnRecord = borrowing.ReturnRecord;
        if (returnRecord is null)
        {
            returnRecord = new ReturnRecord(borrowing.RequestId);
            await _borrowingRepository.AddReturnRecordAsync(returnRecord, ct);
        }

        try
        {
            returnRecord.OpenDispute(request.Reason);
        }
        catch (InvalidOperationException ex)
        {
            throw new ConflictException(ex.Message, "DISPUTE_ALREADY_EXISTS");
        }

        await _unitOfWork.SaveChangesAsync(ct);

        var updated = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var otherPartyId = isBorrower ? updated.Equipment.OwnerId : updated.BorrowerId;
        await NotifySafeAsync(
            otherPartyId,
            NotificationType.DisputeOpened,
            "Return Dispute Opened",
            $"A return dispute was opened for '{updated.Equipment.Title}': {request.Reason.Trim()}",
            "BorrowingRequest",
            updated.RequestId,
            userId,
            ct);

        if (_notificationService is not null)
        {
            var (admins, _) = await _userRepository.GetPagedUsersAsync(null, UserRole.Admin, "active", 1, 50, ct);
            foreach (var admin in admins)
            {
                await NotifySafeAsync(
                    admin.UserId,
                    NotificationType.DisputeOpened,
                    "New Return Dispute Requires Review",
                    $"Dispute opened on request #{updated.RequestId} ('{updated.Equipment.Title}'): {request.Reason.Trim()}",
                    "BorrowingRequest",
                    updated.RequestId,
                    userId,
                    ct);
            }
        }

        return BorrowingMapper.MapToResponse(updated);
    }

    public async Task<IReadOnlyList<BorrowingResponse>> GetDisputedAsync(
        CancellationToken ct = default)
    {
        var requests = await _borrowingRepository.GetDisputedAsync(ct);
        return requests.Select(BorrowingMapper.MapToResponse).ToList();
    }

    public async Task<BorrowingResponse> ResolveDisputeAsync(
        int adminId,
        int requestId,
        ResolveDisputeRequest request,
        CancellationToken ct = default)
    {
        var admin = await EnsureActiveAdminAsync(adminId, ct);

        if (string.IsNullOrWhiteSpace(request.ResolutionNote) || request.ResolutionNote.Trim().Length > 1000)
        {
            throw new DomainValidationException(
                "Resolution note is required and cannot exceed 1000 characters.",
                "INVALID_RESOLUTION_NOTE");
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        if (borrowing.ReturnRecord is null || borrowing.ReturnRecord.DisputeStatus != DisputeStatus.Open)
        {
            throw new ConflictException(
                "Only open disputes can be resolved.",
                "DISPUTE_NOT_OPEN");
        }

        borrowing.ReturnRecord.ResolveDispute(admin, request.ResolutionNote);

        if (request.FinalizeReturn)
        {
            borrowing.ReturnRecord.FinalizeReturnByAdmin(admin);
            if (borrowing.Status == BorrowingStatus.HandedOver)
            {
                borrowing.MarkAsReturned();
            }

            if (!borrowing.Equipment.IsRemoved
                && borrowing.Equipment.AvailabilityStatus == AvailabilityStatus.OnLoan)
            {
                borrowing.Equipment.MarkAsAvailable();
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);

        var updated = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var title = request.FinalizeReturn ? "Dispute Resolved & Return Finalized" : "Dispute Resolved";
        var msg = $"An administrator resolved the dispute for '{updated.Equipment.Title}': {request.ResolutionNote.Trim()}";
        await NotifySafeAsync(updated.BorrowerId, NotificationType.DisputeResolved, title, msg, "BorrowingRequest", updated.RequestId, adminId, ct);
        await NotifySafeAsync(updated.Equipment.OwnerId, NotificationType.DisputeResolved, title, msg, "BorrowingRequest", updated.RequestId, adminId, ct);

        return BorrowingMapper.MapToResponse(updated);
    }

    public async Task<BorrowingResponse> FinalizeDisputedReturnAsync(
        int adminId,
        int requestId,
        CancellationToken ct = default)
    {
        var admin = await EnsureActiveAdminAsync(adminId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        if (borrowing.ReturnRecord is null
            || borrowing.ReturnRecord.DisputeStatus != DisputeStatus.Resolved
            || borrowing.ReturnRecord.CompletedAt.HasValue)
        {
            throw new ConflictException(
                "Only unresolved-return disputes that are already resolved can be finalized.",
                "DISPUTE_CANNOT_BE_FINALIZED");
        }

        borrowing.ReturnRecord.FinalizeReturnByAdmin(admin);

        if (borrowing.Status == BorrowingStatus.HandedOver)
        {
            borrowing.MarkAsReturned();
        }

        if (!borrowing.Equipment.IsRemoved
            && borrowing.Equipment.AvailabilityStatus == AvailabilityStatus.OnLoan)
        {
            borrowing.Equipment.MarkAsAvailable();
        }

        await _unitOfWork.SaveChangesAsync(ct);

        var updated = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var msg = $"An administrator finalized the return for '{updated.Equipment.Title}'.";
        await NotifySafeAsync(updated.BorrowerId, NotificationType.DisputeResolved, "Disputed Return Finalized", msg, "BorrowingRequest", updated.RequestId, adminId, ct);
        await NotifySafeAsync(updated.Equipment.OwnerId, NotificationType.DisputeResolved, "Disputed Return Finalized", msg, "BorrowingRequest", updated.RequestId, adminId, ct);

        return BorrowingMapper.MapToResponse(updated);
    }

    private async Task NotifySafeAsync(
        int recipientUserId,
        NotificationType type,
        string title,
        string message,
        string? relatedEntityType,
        int? relatedEntityId,
        int? senderUserId,
        CancellationToken ct)
    {
        if (_notificationService is null)
        {
            return;
        }

        await _notificationService.NotifySystemAsync(
            recipientUserId,
            type,
            title,
            message,
            relatedEntityType,
            relatedEntityId,
            senderUserId,
            ct);
    }

    private async Task<User> EnsureActiveAdminAsync(int adminId, CancellationToken ct)
    {
        var user = await _userRepository.GetActiveByIdAsync(adminId, ct);

        if (user is null || user.IsSuspended || user.Role != UserRole.Admin)
        {
            throw new ForbiddenAccessException(
                "Only active administrators can manage disputes.",
                "ADMIN_ACCESS_DENIED");
        }

        return user;
    }

    private async Task EnsureActiveStudentAsync(int userId, CancellationToken ct)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, ct);

        if (user is null || user.IsSuspended || user.Role != UserRole.Student)
        {
            throw new ForbiddenAccessException(
                "Only active students can manage borrowing requests.",
                "BORROWING_ACCESS_DENIED");
        }
    }

    private static ResourceNotFoundException RequestNotFound(int id) =>
        new($"Borrowing request {id} was not found.", "BORROWING_NOT_FOUND");
}