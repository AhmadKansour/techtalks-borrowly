namespace Borrowly.Application.DTOs.Borrowing;

public sealed class OpenDisputeRequest
{
    public string Reason { get; init; } = string.Empty;
}
