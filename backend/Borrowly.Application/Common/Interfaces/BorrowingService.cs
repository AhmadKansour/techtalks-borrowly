using Borrowly.Application.DTOs.Borrowing;

namespace Borrowly.Application.Common.Interfaces;

public interface IBorrowingService
{
    Task<BorrowingResponse> CreateAsync(
        int borrowerId,
        CreateBorrowingRequest request,
        CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingResponse>> GetOutgoingAsync(
        int borrowerId,
        CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingResponse>> GetIncomingAsync(
        int ownerId,
        CancellationToken ct = default);

    Task<BorrowingResponse> ApproveAsync(
        int ownerId,
        int requestId,
        ApproveBorrowingRequest request,
        CancellationToken ct = default);

    Task<BorrowingResponse> RejectAsync(
        int ownerId,
        int requestId,
        CancellationToken ct = default);

    Task<BorrowingResponse> CancelAsync(
        int borrowerId,
        int requestId,
        CancellationToken ct = default);

    Task<BorrowingResponse> ConfirmHandoverAsync(
        int userId,
        int requestId,
        CancellationToken ct = default);

    Task<BorrowingResponse> ConfirmReturnAsync(
        int userId,
        int requestId,
        CancellationToken ct = default);

    Task<BorrowingResponse> OpenDisputeAsync(
        int userId,
        int requestId,
        OpenDisputeRequest request,
        CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingResponse>> GetDisputedAsync(
        CancellationToken ct = default);

    Task<BorrowingResponse> ResolveDisputeAsync(
        int adminId,
        int requestId,
        ResolveDisputeRequest request,
        CancellationToken ct = default);

    Task<BorrowingResponse> FinalizeDisputedReturnAsync(
        int adminId,
        int requestId,
        CancellationToken ct = default);
}