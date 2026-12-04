using Borrowly.Domain.Entities;

namespace Borrowly.Application.Common.Interfaces;

public interface IBorrowingRepository
{
    Task<BorrowingRequest?> GetByIdAsync(int requestId, CancellationToken ct = default);

    Task<bool> HasActiveBorrowingAsync(int equipmentId, CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingRequest>> GetOutgoingAsync(int borrowerId, CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingRequest>> GetIncomingAsync(int ownerId, CancellationToken ct = default);

    Task AddAsync(BorrowingRequest request, CancellationToken ct = default);

    /// <summary>
    /// Approves a pending request. Throws
    /// <see cref="Common.Exceptions.DuplicateActiveBorrowingException"/>
    /// when another request for the same equipment is already active.
    /// </summary>
    Task ApproveAsync(BorrowingRequest request, int approvedDurationDays, CancellationToken ct = default);

    Task RejectAsync(BorrowingRequest request, CancellationToken ct = default);

    Task CancelAsync(BorrowingRequest request, CancellationToken ct = default);

    Task AddHandoverRecordAsync(HandoverRecord record, CancellationToken ct = default);

    Task AddReturnRecordAsync(ReturnRecord record, CancellationToken ct = default);

    Task<IReadOnlyList<BorrowingRequest>> GetDisputedAsync(CancellationToken ct = default);
}