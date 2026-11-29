namespace Borrowly.Application.DTOs.Equipment;

public sealed class EquipmentResponse
{
    public int EquipmentId { get; init; }

    public int OwnerId { get; init; }

    public int CategoryId { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public byte[] RowVersion { get; init; } = [];

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string AvailabilityStatus { get; init; }
        = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime? UpdatedAt { get; init; }

    public IReadOnlyList<string> ImageUrls { get; init; }
        = Array.Empty<string>();
}