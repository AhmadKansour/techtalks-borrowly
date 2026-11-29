using System.ComponentModel.DataAnnotations;

namespace Borrowly.Application.DTOs.Equipment;

public sealed class UpdateEquipmentRequest
{
    // Optional snapshot from a previous equipment response, encoded as base64 in JSON.
    [MinLength(8), MaxLength(8)]
    public byte[]? RowVersion { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Required]
    [MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;
}
