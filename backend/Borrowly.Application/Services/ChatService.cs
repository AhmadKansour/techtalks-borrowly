using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Chat;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Borrowly.Application.Services;

public sealed class ChatService : IChatService
{
    private static readonly SemaphoreSlim[] ChatLocks =
        Enumerable.Range(0, 256)
            .Select(_ => new SemaphoreSlim(1, 1))
            .ToArray();

    private static SemaphoreSlim GetChatLock(int requestId)
        => ChatLocks[(int)((uint)requestId % (uint)ChatLocks.Length)];

    private static async Task<T> WithChatLockAsync<T>(
        int requestId,
        Func<Task<T>> action,
        CancellationToken ct)
    {
        var gate = GetChatLock(requestId);
        await gate.WaitAsync(ct);

        try
        {
            return await action();
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task WithChatLockAsync(
        int requestId,
        Func<Task> action,
        CancellationToken ct)
    {
        var gate = GetChatLock(requestId);
        await gate.WaitAsync(ct);

        try
        {
            await action();
        }
        finally
        {
            gate.Release();
        }
    }
    private readonly IChatRepository _chatRepository;
    private readonly IBorrowingRepository _borrowingRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService? _notificationService;
    private readonly ILogger<ChatService>? _logger;

    public ChatService(
        IChatRepository chatRepository,
        IBorrowingRepository borrowingRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        INotificationService? notificationService = null,
        ILogger<ChatService>? logger = null)
    {
        _chatRepository = chatRepository;
        _borrowingRepository = borrowingRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<BorrowingChatResponse> GetChatForParticipantAsync(
        int userId,
        int requestId,
        CancellationToken ct = default)
    {
        await EnsureActiveStudentAsync(userId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        EnsureParticipant(borrowing, userId);

        var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: true, ct);
        if (chat is null)
        {
            return MapEmptyChat(borrowing);
        }

        return MapToResponse(chat, borrowing);
    }

    public Task<ChatMessageResponse> SendMessageAsync(int userId, int requestId, string content, CancellationToken ct = default)
        => WithChatLockAsync(requestId, () => SendMessageCoreAsync(userId, requestId, content, ct), ct);

    private async Task<ChatMessageResponse> SendMessageCoreAsync(
        int userId,
        int requestId,
        string content,
        CancellationToken ct = default)
    {
        var sender = await EnsureActiveStudentAsync(userId, ct);

        if (string.IsNullOrWhiteSpace(content) || content.Trim().Length > 2000)
        {
            throw new DomainValidationException(
                "Message content is required and cannot exceed 2000 characters.",
                "INVALID_CHAT_MESSAGE");
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        EnsureParticipant(borrowing, userId);

        var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: false, ct);
        if (chat is null)
        {
            chat = new BorrowingChat(requestId);
            await _chatRepository.AddChatAsync(chat, ct);
        }

        if (chat.IsDeleted)
        {
            throw new ConflictException(
                "This chat has been deleted by an administrator.",
                "CHAT_DELETED");
        }

        if (chat.IsBlocked)
        {
            throw new ConflictException(
                "This chat has been stopped by an administrator.",
                "CHAT_BLOCKED");
        }

        var message = new ChatMessage(requestId, userId, content);
        await _chatRepository.AddMessageAsync(message, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        var recipientId = borrowing.BorrowerId == userId
            ? borrowing.Equipment.OwnerId
            : borrowing.BorrowerId;

        if (_notificationService is not null)
        {
            try
            {
                await _notificationService.NotifySystemAsync(
                recipientId,
                NotificationType.DirectMessage,
                $"New Chat Message - {borrowing.Equipment.Title}",
                $"{sender.FullName}: {(message.Content.Length > 120 ? message.Content[..120] + "..." : message.Content)}",
                "BorrowingRequest",
                borrowing.RequestId,
                userId,
                ct);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(
                    ex,
                    "Chat message {MessageId} was saved, but its notification failed.",
                    message.ChatMessageId);
            }
        }

        return new ChatMessageResponse
        {
            ChatMessageId = message.ChatMessageId,
            RequestId = message.RequestId,
            SenderUserId = message.SenderUserId,
            SenderName = sender.FullName,
            Content = message.Content,
            SentAt = message.SentAt
        };
    }

    public Task<BorrowingChatResponse> RequestAdminReviewAsync(int userId, int requestId, string reason, CancellationToken ct = default)
        => WithChatLockAsync(requestId, () => RequestAdminReviewCoreAsync(userId, requestId, reason, ct), ct);

    private async Task<BorrowingChatResponse> RequestAdminReviewCoreAsync(
        int userId,
        int requestId,
        string reason,
        CancellationToken ct = default)
    {
        var reporter = await EnsureActiveStudentAsync(userId, ct);

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
        {
            throw new DomainValidationException(
                "A review reason is required and cannot exceed 500 characters.",
                "INVALID_REVIEW_REASON");
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        EnsureParticipant(borrowing, userId);

        var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: true, ct);
        if (chat is null)
        {
            chat = new BorrowingChat(requestId);
            await _chatRepository.AddChatAsync(chat, ct);
        }

        if (chat.IsDeleted)
        {
            throw new ConflictException("This chat has already been deleted.", "CHAT_DELETED");
        }

        chat.RequestAdminReview(userId, reason);
        await _unitOfWork.SaveChangesAsync(ct);

        if (_notificationService is not null)
        {
            var (admins, _) = await _userRepository.GetPagedUsersAsync(null, UserRole.Admin, "active", 1, 50, ct);
            foreach (var admin in admins)
            {
                await _notificationService.NotifySystemAsync(
                    admin.UserId,
                    NotificationType.DisputeOpened,
                    "Chat Review Requested",
                    $"{reporter.FullName} requested admin review for chat on request #{requestId} ('{borrowing.Equipment.Title}'): {reason.Trim()}",
                    "BorrowingRequest",
                    requestId,
                    userId,
                    ct);
            }
        }

        var updated = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: true, ct)
            ?? chat;

        return MapToResponse(updated, borrowing);
    }

    public async Task<bool> CanUserJoinChatAsync(
        int userId,
        bool isAdmin,
        int requestId,
        CancellationToken ct = default)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, ct);

        if (user is null || user.IsSuspended)
        {
            return false;
        }

        if (isAdmin ? user.Role != UserRole.Admin : user.Role != UserRole.Student)
        {
            return false;
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct);
        if (borrowing is null)
        {
            return false;
        }

        if (!isAdmin &&
            (borrowing.BorrowerId == userId || borrowing.Equipment.OwnerId == userId))
        {
            return true;
        }

        if (isAdmin)
        {
            var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: false, ct);
            return chat is not null && chat.IsAdminReviewRequested && !chat.IsDeleted;
        }

        return false;
    }

    public async Task<IReadOnlyList<AdminFlaggedChatSummaryResponse>> GetFlaggedChatsForAdminAsync(
        CancellationToken ct = default)
    {
        var flagged = await _chatRepository.GetFlaggedForAdminAsync(ct);
        return flagged.Select(c => new AdminFlaggedChatSummaryResponse
        {
            RequestId = c.RequestId,
            EquipmentTitle = c.BorrowingRequest.Equipment.Title,
            BorrowerName = c.BorrowingRequest.Borrower.FullName,
            OwnerName = c.BorrowingRequest.Equipment.Owner.FullName,
            AdminReviewReason = c.AdminReviewReason,
            AdminReviewRequestedAt = c.AdminReviewRequestedAt,
            IsBlocked = c.IsBlocked,
            BlockReason = c.BlockReason,
            MessageCount = c.Messages.Count
        }).ToList();
    }

    public async Task<BorrowingChatResponse> GetChatForAdminAsync(int requestId, CancellationToken ct = default)
    {
        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: true, ct);
        if (chat is null || !chat.IsAdminReviewRequested)
        {
            throw new ForbiddenAccessException(
                "Administrators can only view chats after a participant requests review.",
                "CHAT_REVIEW_NOT_REQUESTED");
        }

        return MapToResponse(chat, borrowing);
    }

    public Task<BorrowingChatResponse> BlockChatByAdminAsync(int adminId, int requestId, string reason, CancellationToken ct = default)
        => WithChatLockAsync(requestId, () => BlockChatByAdminCoreAsync(adminId, requestId, reason, ct), ct);

    private async Task<BorrowingChatResponse> BlockChatByAdminCoreAsync(
        int adminId,
        int requestId,
        string reason,
        CancellationToken ct = default)
    {
        await EnsureActiveAdminAsync(adminId, ct);

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
        {
            throw new DomainValidationException(
                "A block reason is required and cannot exceed 500 characters.",
                "INVALID_BLOCK_REASON");
        }

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: true, ct);
        if (chat is null || !chat.IsAdminReviewRequested)
        {
            throw new ForbiddenAccessException(
                "Only chats flagged for admin review can be stopped by an administrator.",
                "CHAT_REVIEW_NOT_REQUESTED");
        }

        if (chat.IsDeleted)
        {
            throw new ConflictException("Deleted chat cannot be blocked.", "CHAT_DELETED");
        }

        chat.Block(adminId, reason);
        await _unitOfWork.SaveChangesAsync(ct);

        if (_notificationService is not null)
        {
            var msg = $"An administrator stopped the chat for '{borrowing.Equipment.Title}': {reason.Trim()}";
            await _notificationService.NotifySystemAsync(borrowing.BorrowerId, NotificationType.AccountNotice, "Borrowing Chat Stopped", msg, "BorrowingRequest", requestId, adminId, ct);
            await _notificationService.NotifySystemAsync(borrowing.Equipment.OwnerId, NotificationType.AccountNotice, "Borrowing Chat Stopped", msg, "BorrowingRequest", requestId, adminId, ct);
        }

        return MapToResponse(chat, borrowing);
    }

    public Task DeleteChatByAdminAsync(int adminId, int requestId, CancellationToken ct = default)
        => WithChatLockAsync(requestId, () => DeleteChatByAdminCoreAsync(adminId, requestId, ct), ct);

    private async Task DeleteChatByAdminCoreAsync(int adminId, int requestId, CancellationToken ct = default)
    {
        await EnsureActiveAdminAsync(adminId, ct);

        var borrowing = await _borrowingRepository.GetByIdAsync(requestId, ct)
            ?? throw RequestNotFound(requestId);

        var chat = await _chatRepository.GetByRequestIdAsync(requestId, includeMessages: true, ct);
        if (chat is null || !chat.IsAdminReviewRequested)
        {
            throw new ForbiddenAccessException(
                "Only chats flagged for admin review can be deleted by an administrator.",
                "CHAT_REVIEW_NOT_REQUESTED");
        }

        await _chatRepository.DeleteMessagesByRequestIdAsync(requestId, ct);
        chat.MarkDeleted(adminId);
        await _unitOfWork.SaveChangesAsync(ct);

        if (_notificationService is not null)
        {
            var msg = $"An administrator removed the chat for '{borrowing.Equipment.Title}' following a review request.";
            await _notificationService.NotifySystemAsync(borrowing.BorrowerId, NotificationType.AccountNotice, "Borrowing Chat Deleted", msg, "BorrowingRequest", requestId, adminId, ct);
            await _notificationService.NotifySystemAsync(borrowing.Equipment.OwnerId, NotificationType.AccountNotice, "Borrowing Chat Deleted", msg, "BorrowingRequest", requestId, adminId, ct);
        }
    }

    private async Task<User> EnsureActiveStudentAsync(int userId, CancellationToken ct)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, ct);
        if (user is null || user.IsSuspended || user.Role != UserRole.Student)
        {
            throw new ForbiddenAccessException(
                "Only active students can participate in borrowing chats.",
                "CHAT_ACCESS_DENIED");
        }

        return user;
    }

    private async Task EnsureActiveAdminAsync(int adminId, CancellationToken ct)
    {
        var user = await _userRepository.GetActiveByIdAsync(adminId, ct);
        if (user is null || user.IsSuspended || user.Role != UserRole.Admin)
        {
            throw new ForbiddenAccessException(
                "Only active administrators can moderate chats.",
                "ADMIN_ACCESS_DENIED");
        }
    }

    private static void EnsureParticipant(BorrowingRequest borrowing, int userId)
    {
        if (borrowing.BorrowerId != userId && borrowing.Equipment.OwnerId != userId)
        {
            throw new ForbiddenAccessException(
                "Only the borrower or equipment owner can access this chat.",
                "CHAT_NOT_PARTICIPANT");
        }
    }

    private static ResourceNotFoundException RequestNotFound(int id) =>
        new($"Borrowing request {id} was not found.", "BORROWING_NOT_FOUND");

    private static BorrowingChatResponse MapEmptyChat(BorrowingRequest borrowing) => new()
    {
        RequestId = borrowing.RequestId,
        EquipmentId = borrowing.EquipmentId,
        EquipmentTitle = borrowing.Equipment.Title,
        BorrowerId = borrowing.BorrowerId,
        BorrowerName = borrowing.Borrower.FullName,
        OwnerId = borrowing.Equipment.OwnerId,
        OwnerName = borrowing.Equipment.Owner.FullName
    };

    private static BorrowingChatResponse MapToResponse(BorrowingChat chat, BorrowingRequest borrowing) => new()
    {
        RequestId = borrowing.RequestId,
        EquipmentId = borrowing.EquipmentId,
        EquipmentTitle = borrowing.Equipment.Title,
        BorrowerId = borrowing.BorrowerId,
        BorrowerName = borrowing.Borrower.FullName,
        OwnerId = borrowing.Equipment.OwnerId,
        OwnerName = borrowing.Equipment.Owner.FullName,
        IsAdminReviewRequested = chat.IsAdminReviewRequested,
        AdminReviewRequestedByUserId = chat.AdminReviewRequestedByUserId,
        AdminReviewReason = chat.AdminReviewReason,
        AdminReviewRequestedAt = chat.AdminReviewRequestedAt,
        IsBlocked = chat.IsBlocked,
        BlockReason = chat.BlockReason,
        BlockedAt = chat.BlockedAt,
        IsDeleted = chat.IsDeleted,
        Messages = chat.IsDeleted
            ? Array.Empty<ChatMessageResponse>()
            : chat.Messages
                .OrderBy(m => m.SentAt)
                .ThenBy(m => m.ChatMessageId)
                .Select(m => new ChatMessageResponse
                {
                    ChatMessageId = m.ChatMessageId,
                    RequestId = m.RequestId,
                    SenderUserId = m.SenderUserId,
                    SenderName = m.SenderUser?.FullName ?? "Student",
                    Content = m.Content,
                    SentAt = m.SentAt
                })
                .ToList()
    };
}
