using System.ComponentModel.DataAnnotations;

namespace Borrowly.Application.DTOs.Equipment;

public sealed class CreateEquipmentRequest
{
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;
}