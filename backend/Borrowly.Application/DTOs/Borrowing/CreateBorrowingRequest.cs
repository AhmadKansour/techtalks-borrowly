using System.ComponentModel.DataAnnotations;

namespace Borrowly.Application.DTOs.Borrowing;

public sealed class CreateBorrowingRequest
{
    [Range(1, int.MaxValue)]
    public int EquipmentId { get; set; }

    [Range(1, 90)]
    public int DurationDays { get; set; }
}