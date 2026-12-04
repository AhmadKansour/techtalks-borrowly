namespace Borrowly.Application.DTOs.Borrowing;

public sealed class ResolveDisputeRequest
{
    public string ResolutionNote { get; init; } = string.Empty;
    public bool FinalizeReturn { get; init; } = true;
}
