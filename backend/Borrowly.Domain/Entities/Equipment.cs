
using Borrowly.Domain.Common;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents equipment listed by a user for borrowing.
/// Supports soft deletion and optimistic concurrency.
/// </summary>
public class Equipment : IAuditableEntity
{
    public int EquipmentId { get; private set; }

    public int OwnerId { get; private set; }

    public int CategoryId { get; private set; }

    public string Title { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public AvailabilityStatus AvailabilityStatus { get; private set; }

    // Soft deletion
    public bool IsRemoved { get; private set; }

    public int? RemovedByUserId { get; private set; }

    public DateTime? RemovedAt { get; private set; }

    public string? RemovalReason { get; private set; }

    // Audit fields
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // SQL Server rowversion
    public byte[] RowVersion { get; set; } = null!;

    // Navigation properties
    public User Owner { get; private set; } = null!;

    public Category Category { get; private set; } = null!;

    public User? RemovedBy { get; private set; }

    public ICollection<EquipmentImage> Images { get; private set; }
        = new List<EquipmentImage>();

    public ICollection<BorrowingRequest> BorrowingRequests { get; private set; }
        = new List<BorrowingRequest>();

    // Required by EF Core
    protected Equipment() { }

    public Equipment(
        int ownerId,
        int categoryId,
        string title,
        string description)
    {
        if (ownerId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(ownerId),
                "Owner ID must be greater than zero.");

        if (categoryId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(categoryId),
                "Category ID must be greater than zero.");

        OwnerId = ownerId;
        CategoryId = categoryId;

        SetDetails(title, description);

        AvailabilityStatus = AvailabilityStatus.Available;
        IsRemoved = false;
        CreatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(string title, string description)
    {
        EnsureNotRemoved();

        SetDetails(title, description);
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(string title, string description, int categoryId)
    {
        if (categoryId <= 0)
            throw new ArgumentOutOfRangeException(nameof(categoryId));

        UpdateDetails(title, description);
        CategoryId = categoryId;
    }

    /// <summary>
    /// Removes equipment through the normal removal process.
    /// Equipment currently on loan cannot be removed this way.
    /// </summary>
    public void Remove(int actorId, string reason)
    {
        ValidateActorId(actorId);
        EnsureNotRemoved();

        if (AvailabilityStatus == AvailabilityStatus.OnLoan)
            throw new InvalidOperationException(
                "Equipment cannot be removed while it is on loan.");

        ApplyRemoval(actorId, reason);
    }

    /// <summary>
    /// Removes equipment through an authorized administrative operation.
    /// Unlike normal removal, this operation allows equipment currently on loan
    /// to be soft-deleted. Existing borrowing records are not modified.
    /// The caller must verify administrator authorization.
    /// </summary>
    public void RemoveByAdmin(int adminId, string reason)
    {
        ValidateActorId(adminId);
        EnsureNotRemoved();

        ApplyRemoval(adminId, reason);
    }

    private void ApplyRemoval(int actorId, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "A removal reason is required.",
                nameof(reason));

        reason = reason.Trim();

        if (reason.Length > 300)
            throw new ArgumentException(
                "Removal reason cannot exceed 300 characters.",
                nameof(reason));

        IsRemoved = true;
        RemovedByUserId = actorId;
        RemovedAt = DateTime.UtcNow;
        RemovalReason = reason;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void ValidateActorId(int actorId)
    {
        if (actorId <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(actorId),
                "Actor ID must be greater than zero.");
    }

    private void SetDetails(string title, string description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException(
                "Equipment title is required.",
                nameof(title));

        title = title.Trim();

        if (title.Length > 120)
            throw new ArgumentException(
                "Equipment title cannot exceed 120 characters.",
                nameof(title));

        if (description is null)
            throw new ArgumentNullException(nameof(description));

        description = description.Trim();

        if (description.Length > 2000)
            throw new ArgumentException(
                "Equipment description cannot exceed 2000 characters.",
                nameof(description));

        Title = title;
        Description = description;
    }

    public void MarkAsOnLoan()
    {
        EnsureNotRemoved();

        if (AvailabilityStatus != AvailabilityStatus.Available)
            throw new InvalidOperationException(
                "Only available equipment can be marked as on loan.");

        AvailabilityStatus = AvailabilityStatus.OnLoan;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkAsAvailable()
    {
        EnsureNotRemoved();

        if (AvailabilityStatus != AvailabilityStatus.OnLoan)
            throw new InvalidOperationException(
                "Only equipment currently on loan can be marked as available.");

        AvailabilityStatus = AvailabilityStatus.Available;
        UpdatedAt = DateTime.UtcNow;
    }

    private void EnsureNotRemoved()
    {
        if (IsRemoved)
            throw new InvalidOperationException(
                "Removed equipment cannot be modified.");
    }
}
