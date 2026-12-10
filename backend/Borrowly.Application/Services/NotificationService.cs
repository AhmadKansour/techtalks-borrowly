using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Notifications;
using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Services;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationPublisher? _notificationPublisher;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork, INotificationPublisher? notificationPublisher = null)
    {
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _notificationPublisher = notificationPublisher;
    }

    public async Task<NotificationListResponse> GetMyNotificationsAsync(
        int userId,
        bool unreadOnly = false,
        int limit = 50,
        CancellationToken ct = default)
    {
        await EnsureActiveUserAsync(userId, ct);

        var items = await _notificationRepository.GetForUserAsync(userId, unreadOnly, limit, ct);
        var unreadCount = await _notificationRepository.GetUnreadCountAsync(userId, ct);

        return new NotificationListResponse
        {
            Items = items.Select(MapToResponse).ToList(),
            UnreadCount = unreadCount
        };
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken ct = default)
    {
        await EnsureActiveUserAsync(userId, ct);
        return await _notificationRepository.GetUnreadCountAsync(userId, ct);
    }

    public async Task<NotificationResponse> MarkAsReadAsync(
        int userId,
        int notificationId,
        CancellationToken ct = default)
    {
        await EnsureActiveUserAsync(userId, ct);

        var notification = await _notificationRepository.GetByIdAsync(notificationId, ct)
            ?? throw new ResourceNotFoundException(
                $"Notification {notificationId} was not found.",
                "NOTIFICATION_NOT_FOUND");

        if (notification.RecipientUserId != userId)
        {
            throw new ForbiddenAccessException(
                "You cannot modify another user's notification.",
                "NOTIFICATION_ACCESS_DENIED");
        }

        notification.MarkAsRead();
        await _unitOfWork.SaveChangesAsync(ct);

        return MapToResponse(notification);
    }

    public async Task<int> MarkAllAsReadAsync(int userId, CancellationToken ct = default)
    {
        await EnsureActiveUserAsync(userId, ct);
        var count = await _notificationRepository.MarkAllAsReadAsync(userId, ct);
        if (count > 0)
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return count;
    }

    public async Task<NotificationResponse> SendNotificationAsync(
        int senderUserId,
        SendNotificationRequest request,
        CancellationToken ct = default)
    {
        var sender = await EnsureActiveUserAsync(senderUserId, ct);

        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 150)
        {
            throw new DomainValidationException(
                "Notification title is required and cannot exceed 150 characters.",
                "INVALID_NOTIFICATION_TITLE");
        }

        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 1000)
        {
            throw new DomainValidationException(
                "Notification message is required and cannot exceed 1000 characters.",
                "INVALID_NOTIFICATION_MESSAGE");
        }

        User? recipient = null;
        if (request.RecipientUserId.HasValue && request.RecipientUserId.Value > 0)
        {
            recipient = await _userRepository.GetActiveByIdAsync(request.RecipientUserId.Value, ct);
        }
        else if (!string.IsNullOrWhiteSpace(request.RecipientEmail))
        {
            recipient = await _userRepository.GetByEmailAsync(request.RecipientEmail.Trim().ToLowerInvariant(), ct);
        }
        else
        {
            throw new DomainValidationException(
                "Either recipientUserId or recipientEmail is required.",
                "RECIPIENT_REQUIRED");
        }

        if (recipient is null || recipient.IsDeleted || recipient.IsSuspended)
        {
            throw new ResourceNotFoundException(
                "Recipient user was not found.",
                "RECIPIENT_NOT_FOUND");
        }

        if (recipient.UserId == sender.UserId)
        {
            throw new DomainValidationException(
                "You cannot send a notification to yourself.",
                "CANNOT_NOTIFY_SELF");
        }

        var notification = new Notification(
            recipient.UserId,
            NotificationType.DirectMessage,
            request.Title,
            request.Message,
            sender.UserId,
            request.RelatedEntityType,
            request.RelatedEntityId);

        await _notificationRepository.AddAsync(notification, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        if (_notificationPublisher is not null)
        {
            await _notificationPublisher.PublishAsync(
                notification.RecipientUserId, CancellationToken.None);
        }

        var created = await _notificationRepository.GetByIdAsync(notification.NotificationId, ct)
            ?? notification;

        return MapToResponse(created);
    }

    public async Task<int> SendBroadcastAsync(
        int adminUserId,
        BroadcastNotificationRequest request,
        CancellationToken ct = default)
    {
        var admin = await EnsureActiveUserAsync(adminUserId, ct);
        if (admin.Role != UserRole.Admin)
        {
            throw new ForbiddenAccessException(
                "Only administrators can broadcast notifications.",
                "ADMIN_ACCESS_DENIED");
        }

        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 150)
        {
            throw new DomainValidationException(
                "Notification title is required and cannot exceed 150 characters.",
                "INVALID_NOTIFICATION_TITLE");
        }

        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 1000)
        {
            throw new DomainValidationException(
                "Notification message is required and cannot exceed 1000 characters.",
                "INVALID_NOTIFICATION_MESSAGE");
        }

        var (users, _) = await _userRepository.GetPagedUsersAsync(
            search: null,
            role: null,
            status: "active",
            page: 1,
            pageSize: 500,
            ct: ct);

        var targets = users
            .Where(u => !u.IsDeleted && !u.IsSuspended && u.UserId != admin.UserId)
            .Select(u => new Notification(
                u.UserId,
                NotificationType.System,
                request.Title,
                request.Message,
                admin.UserId))
            .ToList();

        if (targets.Count == 0)
        {
            return 0;
        }

        await _notificationRepository.AddRangeAsync(targets, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        if (_notificationPublisher is not null)
        {
            foreach (var target in targets)
            {
                await _notificationPublisher.PublishAsync(
                    target.RecipientUserId, CancellationToken.None);
            }
        }

        return targets.Count;
    }

    public async Task<IReadOnlyList<NotificationRecipientResponse>> GetRecipientDirectoryAsync(
        int currentUserId,
        string? search = null,
        CancellationToken ct = default)
    {
        await EnsureActiveUserAsync(currentUserId, ct);

        var (users, _) = await _userRepository.GetPagedUsersAsync(
            search: search,
            role: null,
            status: "active",
            page: 1,
            pageSize: 50,
            ct: ct);

        return users
            .Where(u => !u.IsDeleted && !u.IsSuspended && u.UserId != currentUserId)
            .Select(u => new NotificationRecipientResponse
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role.ToString()
            })
            .ToList();
    }

    public async Task NotifySystemAsync(
        int recipientUserId,
        NotificationType type,
        string title,
        string message,
        string? relatedEntityType = null,
        int? relatedEntityId = null,
        int? senderUserId = null,
        CancellationToken ct = default)
    {
        if (recipientUserId <= 0)
        {
            return;
        }

        var notification = new Notification(
            recipientUserId,
            type,
            title,
            message,
            senderUserId,
            relatedEntityType,
            relatedEntityId);

        await _notificationRepository.AddAsync(notification, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        if (_notificationPublisher is not null)
        {
            await _notificationPublisher.PublishAsync(
                notification.RecipientUserId, CancellationToken.None);
        }
    }

    private async Task<User> EnsureActiveUserAsync(int userId, CancellationToken ct)
    {
        var user = await _userRepository.GetActiveByIdAsync(userId, ct);
        if (user is null || user.IsSuspended)
        {
            throw new ForbiddenAccessException(
                "Only active users can access notifications.",
                "USER_INACTIVE");
        }

        return user;
    }

    private static NotificationResponse MapToResponse(Notification n) => new()
    {
        NotificationId = n.NotificationId,
        RecipientUserId = n.RecipientUserId,
        SenderUserId = n.SenderUserId,
        SenderName = n.SenderUser?.FullName ?? "Borrowly System",
        Type = n.Type.ToString(),
        Title = n.Title,
        Message = n.Message,
        RelatedEntityType = n.RelatedEntityType,
        RelatedEntityId = n.RelatedEntityId,
        IsRead = n.IsRead,
        ReadAt = n.ReadAt,
        CreatedAt = n.CreatedAt
    };
}
