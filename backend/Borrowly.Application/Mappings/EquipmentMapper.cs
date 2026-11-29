using Borrowly.Application.DTOs.Equipment;
using Borrowly.Domain.Entities;

namespace Borrowly.Application.Mappings;

public static class EquipmentMapper
{
    public static EquipmentResponse MapToResponse(
        Equipment equipment)
    {
        return new EquipmentResponse
        {
            EquipmentId = equipment.EquipmentId,
            OwnerId = equipment.OwnerId,
            CategoryId = equipment.CategoryId,
            CategoryName = equipment.Category.Name,
            RowVersion = equipment.RowVersion,
            Title = equipment.Title,
            Description = equipment.Description,
            AvailabilityStatus =
                equipment.AvailabilityStatus.ToString(),
            CreatedAt = equipment.CreatedAt,
            UpdatedAt = equipment.UpdatedAt,

            ImageUrls = equipment.Images
                .OrderBy(i => i.DisplayOrder)
                .Select(i => i.ImageUrl)
                .ToList()
        };
    }
}