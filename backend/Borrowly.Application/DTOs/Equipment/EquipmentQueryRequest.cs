using System.ComponentModel.DataAnnotations;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.DTOs.Equipment;

public sealed class EquipmentQueryRequest
{
    [MaxLength(120)]
    public string? Search { get; set; }

    [Range(1, int.MaxValue)]
    public int? CategoryId { get; set; }

    public AvailabilityStatus? AvailabilityStatus
    { get; set; }

    public string SortBy { get; set; } = "newest";

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}