using Borrowly.Application.DTOs.Chat;

namespace Borrowly.Application.Common.Interfaces;

public interface IChatService
{
    Task<BorrowingChatResponse> GetChatForParticipantAsync(int userId, int requestId, CancellationToken ct = default);

    Task<ChatMessageResponse> SendMessageAsync(int userId, int requestId, string content, CancellationToken ct = default);

    Task<BorrowingChatResponse> RequestAdminReviewAsync(int userId, int requestId, string reason, CancellationToken ct = default);

    Task<bool> CanUserJoinChatAsync(int userId, bool isAdmin, int requestId, CancellationToken ct = default);

    Task<IReadOnlyList<AdminFlaggedChatSummaryResponse>> GetFlaggedChatsForAdminAsync(CancellationToken ct = default);

    Task<BorrowingChatResponse> GetChatForAdminAsync(int requestId, CancellationToken ct = default);

    Task<BorrowingChatResponse> BlockChatByAdminAsync(int adminId, int requestId, string reason, CancellationToken ct = default);

    Task DeleteChatByAdminAsync(int adminId, int requestId, CancellationToken ct = default);
}
