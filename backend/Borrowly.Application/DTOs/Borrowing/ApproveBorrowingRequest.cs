using System.ComponentModel.DataAnnotations;

namespace Borrowly.Application.DTOs.Borrowing;

public sealed class ApproveBorrowingRequest
{
    [Range(1, 90)]
    public int ApprovedDurationDays { get; set; }
}