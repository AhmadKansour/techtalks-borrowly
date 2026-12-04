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

    public BorrowingService(
        IBorrowingRepository borrowingRepository,
        IEquipmentRepository equipmentRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _borrowingRepository = borrowingRepository;
        _equipmentRepository = equipmentRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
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

        return BorrowingMapper.MapToResponse(borrowing);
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