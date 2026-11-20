
namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents an image attached to an equipment listing.
/// Image files are stored outside the database;
/// only their URLs are stored here.
/// </summary>
public class EquipmentImage
{
    public int ImageId { get; private set; }

    public int EquipmentId { get; private set; }

    public string ImageUrl { get; private set; } = null!;

    public int DisplayOrder { get; private set; }

    public DateTime UploadedAt { get; private set; }

    public Equipment Equipment { get; private set; } = null!;

    // Required by Entity Framework Core
    protected EquipmentImage() { }

    public EquipmentImage(
        int equipmentId,
        string imageUrl,
        int displayOrder)
    {
        if (equipmentId <= 0)
            throw new ArgumentException(
                "Equipment ID must be greater than zero.",
                nameof(equipmentId));

        if (string.IsNullOrWhiteSpace(imageUrl))
            throw new ArgumentException(
                "Image URL is required.",
                nameof(imageUrl));

        imageUrl = imageUrl.Trim();

        if (imageUrl.Length > 500)
            throw new ArgumentException(
                "Image URL cannot exceed 500 characters.",
                nameof(imageUrl));

        if (displayOrder < 0)
            throw new ArgumentOutOfRangeException(
                nameof(displayOrder),
                "Display order cannot be negative.");

        EquipmentId = equipmentId;
        ImageUrl = imageUrl;
        DisplayOrder = displayOrder;
        UploadedAt = DateTime.UtcNow;
    }
}
