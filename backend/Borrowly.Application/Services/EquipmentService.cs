using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Equipment;
using Borrowly.Application.Mappings;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Services;

public sealed class EquipmentService : IEquipmentService
{
    private readonly IEquipmentRepository
        _equipmentRepository;

    private readonly ICategoryRepository
        _categoryRepository;

    private readonly IUserRepository
        _userRepository;

    private readonly IUnitOfWork
        _unitOfWork;

    public EquipmentService(
        IEquipmentRepository equipmentRepository,
        ICategoryRepository categoryRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _equipmentRepository = equipmentRepository;
        _categoryRepository = categoryRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<EquipmentResponse>>
        GetMyEquipmentAsync(
            int ownerId,
            CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(ownerId, ct);

        var equipment = await _equipmentRepository
            .GetByOwnerIdAsync(ownerId, ct);

        return equipment
            .Select(EquipmentMapper.MapToResponse)
            .ToList();
    }

    public async Task<EquipmentResponse> CreateAsync(
        int ownerId,
        CreateEquipmentRequest request,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(ownerId, ct);

        var (title, description) = ValidateDetails(request.Title, request.Description);
        await EnsureCategoryExistsAsync(request.CategoryId, ct);

        var equipment = new Equipment(ownerId, request.CategoryId, title, description);
        await _equipmentRepository.AddAsync(equipment, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return EquipmentMapper.MapToResponse(equipment);
    }

    public async Task<EquipmentResponse> GetByIdAsync(int userId, int id, CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(userId, ct);
        var equipment = await _equipmentRepository.GetVisibleByIdAsync(id, ct)
            ?? throw EquipmentNotFound(id);
        return EquipmentMapper.MapToResponse(equipment);
    }

    public async Task<EquipmentResponse> UpdateAsync(
        int userId, int id, UpdateEquipmentRequest request, CancellationToken ct = default)
    {
        var equipment = await GetOwnedEquipmentAsync(userId, id, ct);
        var (title, description) = ValidateDetails(request.Title, request.Description);

        if (request.RowVersion is { } version && !version.SequenceEqual(equipment.RowVersion))
            throw new ConflictException("The equipment has changed. Reload it and try again.", "CONCURRENCY_CONFLICT");

        await EnsureNotActivelyBorrowedAsync(equipment, ct);
        await EnsureCategoryExistsAsync(request.CategoryId, ct);

        equipment.UpdateDetails(title, description, request.CategoryId);
        await _unitOfWork.SaveChangesAsync(ct);

        return EquipmentMapper.MapToResponse(equipment);
    }

    public async Task RemoveAsync(int userId, int id, CancellationToken ct = default)
    {
        var equipment = await GetOwnedEquipmentAsync(userId, id, ct);
        await EnsureNotActivelyBorrowedAsync(equipment, ct);
        equipment.Remove(userId, "Removed by owner.");
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Equipment> GetOwnedEquipmentAsync(int userId, int id, CancellationToken ct)
    {
        await EnsureActiveStudentAsync(userId, ct);
        var equipment = await _equipmentRepository.GetForMutationAsync(id, ct)
            ?? throw EquipmentNotFound(id);

        if (equipment.OwnerId != userId)
            throw new ForbiddenAccessException("Only the owner can modify this equipment.", "EQUIPMENT_NOT_OWNED");

        return equipment;
    }

    private async Task EnsureNotActivelyBorrowedAsync(Equipment equipment, CancellationToken ct)
    {
        if (equipment.AvailabilityStatus == AvailabilityStatus.OnLoan ||
            await _equipmentRepository.HasActiveBorrowingAsync(equipment.EquipmentId, ct))
        {
            throw new ConflictException("Equipment with an active borrowing cannot be modified.",
                "EQUIPMENT_ACTIVE_BORROWING");
        }
    }

    private static ResourceNotFoundException EquipmentNotFound(int id) =>
        new($"Equipment with ID {id} was not found.", "EQUIPMENT_NOT_FOUND");

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken ct)
    {
        if (categoryId <= 0)
        {
            throw new DomainValidationException(
                "Invalid category ID.",
                "INVALID_CATEGORY_ID");
        }

        if (await _categoryRepository.GetByIdAsync(categoryId, ct) is null)
            throw new ResourceNotFoundException($"Category with ID {categoryId} was not found.", "CATEGORY_NOT_FOUND");
    }

    private static (string Title, string Description) ValidateDetails(string? rawTitle, string? rawDescription)
    {
        var title = rawTitle?.Trim() ?? string.Empty;

        var description =
            rawDescription?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title)
            || title.Length > 120)
        {
            throw new DomainValidationException(
                "Title is required and cannot exceed 120 characters.",
                "INVALID_EQUIPMENT_TITLE");
        }

        if (string.IsNullOrWhiteSpace(description)
            || description.Length > 2000)
        {
            throw new DomainValidationException(
                "Description is required and cannot exceed 2000 characters.",
                "INVALID_EQUIPMENT_DESCRIPTION");
        }

        return (title, description);
    }

    private async Task EnsureActiveStudentAsync(
        int userId,
        CancellationToken ct)
    {
        var user = await _userRepository
            .GetActiveByIdAsync(userId, ct);

        if (user is null
            || user.IsSuspended
            || user.Role != UserRole.Student)
        {
            throw new ForbiddenAccessException(
                "Only active students can manage equipment.",
                "EQUIPMENT_ACCESS_DENIED");
        }
    }
    public async Task<EquipmentPagedResponse>
    GetEquipmentAsync(
        int currentUserId,
        EquipmentQueryRequest request,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(
            currentUserId, ct);

        if (request.Page < 1)
        {
            throw new DomainValidationException(
                "Page must be greater than zero.");
        }

        if (request.PageSize < 1 ||
            request.PageSize > 100)
        {
            throw new DomainValidationException(
                "Page size must be between 1 and 100.");
        }

        if ((long)(request.Page - 1) *
            request.PageSize > int.MaxValue)
        {
            throw new DomainValidationException(
                "Requested page is too large.");
        }

        var sortBy = request.SortBy?
            .Trim()
            .ToLowerInvariant() ?? "newest";

        if (sortBy != "newest" &&
            sortBy != "oldest" &&
            sortBy != "title")
        {
            throw new DomainValidationException(
                "SortBy must be newest, oldest or title.");
        }

        if (request.AvailabilityStatus.HasValue &&
            !Enum.IsDefined(
                request.AvailabilityStatus.Value))
        {
            throw new DomainValidationException(
                "Invalid availability status.");
        }

        var (items, totalCount) =
            await _equipmentRepository.GetPagedAsync(
                currentUserId,
                request.Search,
                request.CategoryId,
                request.AvailabilityStatus,
                sortBy,
                request.Page,
                request.PageSize,
                ct);

        return new EquipmentPagedResponse
        {
            Items = items
                .Select(EquipmentMapper.MapToResponse)
                .ToList(),

            Page = request.Page,

            PageSize = request.PageSize,

            TotalCount = totalCount
        };
    }
}