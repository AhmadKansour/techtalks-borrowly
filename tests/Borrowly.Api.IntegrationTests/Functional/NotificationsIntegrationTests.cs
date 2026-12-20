using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Equipment;
using Borrowly.Application.DTOs.Notifications;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class NotificationsIntegrationTests(BorrowlyWebApplicationFactory factory)
{
    private const string NotificationsRoute = "/api/v1/notifications";
    private const string BorrowingRoute = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";

    [Fact]
    public async Task BorrowingOperations_AutomaticallyDeliverNotificationsToParticipants()
    {
        var owner = await StudentAsync("Owner");
        var borrower = await StudentAsync("Borrower");
        var equipmentId = await CreateEquipmentAsync(owner.Client);

        // 1. Borrower creates request -> Owner receives BorrowingRequested notification
        var createResp = await borrower.Client.PostAsJsonAsync(BorrowingRoute, new
        {
            equipmentId,
            durationDays = 4
        });
        createResp.EnsureSuccessStatusCode();
        var borrowing = (await createResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;

        var ownerInbox = await owner.Client.GetFromJsonAsync<NotificationListResponse>(NotificationsRoute);
        Assert.NotNull(ownerInbox);
        Assert.True(ownerInbox.UnreadCount >= 1);
        Assert.Contains(ownerInbox.Items, n =>
            n.Type == "BorrowingRequested" &&
            n.RelatedEntityType == "BorrowingRequest" &&
            n.RelatedEntityId == borrowing.RequestId);

        // 2. Owner approves request -> Borrower receives BorrowingApproved notification
        var approveResp = await owner.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{borrowing.RequestId}/approve",
            new { approvedDurationDays = 4 });
        approveResp.EnsureSuccessStatusCode();

        var borrowerInbox = await borrower.Client.GetFromJsonAsync<NotificationListResponse>(NotificationsRoute);
        Assert.NotNull(borrowerInbox);
        Assert.Contains(borrowerInbox.Items, n =>
            n.Type == "BorrowingApproved" &&
            n.RelatedEntityId == borrowing.RequestId);
    }

    [Fact]
    public async Task DirectNotification_SendReadAndAccessControl_WorksEndToEnd()
    {
        var sender = await StudentAsync("Sender");
        var recipient = await StudentAsync("Recipient");
        var outsider = await StudentAsync("Outsider");

        // Send direct notification
        var sendResp = await sender.Client.PostAsJsonAsync(NotificationsRoute, new
        {
            recipientUserId = recipient.Id,
            title = "Pickup Location",
            message = "Meet at Engineering Building Room 204 at 2 PM."
        });
        Assert.Equal(HttpStatusCode.Created, sendResp.StatusCode);
        var sent = (await sendResp.Content.ReadFromJsonAsync<NotificationResponse>())!;
        Assert.Equal("DirectMessage", sent.Type);
        Assert.False(sent.IsRead);

        // Recipient sees unread count >= 1
        var countResp = await recipient.Client.GetFromJsonAsync<NotificationUnreadCountResponse>(
            $"{NotificationsRoute}/unread-count");
        Assert.NotNull(countResp);
        Assert.Equal(1, countResp.UnreadCount);

        // Outsider cannot mark recipient's notification as read -> 403 Forbidden
        var outsiderRead = await outsider.Client.PostAsync($"{NotificationsRoute}/{sent.NotificationId}/read", null);
        Assert.Equal(HttpStatusCode.Forbidden, outsiderRead.StatusCode);

        var spoofedInbox = await outsider.Client.GetFromJsonAsync<NotificationListResponse>(
            $"{NotificationsRoute}?userId={recipient.Id}&unreadOnly=true");
        Assert.Empty(spoofedInbox!.Items);
        var bulk = await outsider.Client.PostAsync($"{NotificationsRoute}/read-all?userId={recipient.Id}", null);
        Assert.Equal(HttpStatusCode.OK, bulk.StatusCode);
        var remaining = await recipient.Client.GetFromJsonAsync<NotificationListResponse>(
            $"{NotificationsRoute}?unreadOnly=true");
        Assert.Contains(remaining!.Items, item => item.NotificationId == sent.NotificationId && !item.IsRead);

        // Recipient marks as read -> unread count drops to 0
        var markResp = await recipient.Client.PostAsync($"{NotificationsRoute}/{sent.NotificationId}/read", null);
        Assert.Equal(HttpStatusCode.OK, markResp.StatusCode);
        var marked = (await markResp.Content.ReadFromJsonAsync<NotificationResponse>())!;
        Assert.True(marked.IsRead);
        Assert.NotNull(marked.ReadAt);

        var afterCount = await recipient.Client.GetFromJsonAsync<NotificationUnreadCountResponse>(
            $"{NotificationsRoute}/unread-count");
        Assert.Equal(0, afterCount!.UnreadCount);
    }

    [Fact]
    public async Task BroadcastNotification_RequiresAdmin_AndDeliversToActiveUsers()
    {
        var student = await StudentAsync("Student");

        // Student cannot broadcast -> 403 Forbidden
        var forbiddenResp = await student.Client.PostAsJsonAsync($"{NotificationsRoute}/broadcast", new
        {
            title = "Test",
            message = "Should fail"
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // Admin broadcasts -> student receives System notification
        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, admin.AccessToken);

        var broadcastResp = await adminClient.PostAsJsonAsync($"{NotificationsRoute}/broadcast", new
        {
            title = "Campus Maintenance",
            message = "Equipment lab closes at 6 PM today."
        });
        Assert.Equal(HttpStatusCode.OK, broadcastResp.StatusCode);

        var inbox = await student.Client.GetFromJsonAsync<NotificationListResponse>($"{NotificationsRoute}?unreadOnly=true");
        Assert.NotNull(inbox);
        Assert.Contains(inbox.Items, n => n.Title == "Campus Maintenance" && n.Type == "System");

        // Mark all as read
        var markAllResp = await student.Client.PostAsync($"{NotificationsRoute}/read-all", null);
        Assert.Equal(HttpStatusCode.OK, markAllResp.StatusCode);

        var afterUnread = await student.Client.GetFromJsonAsync<NotificationUnreadCountResponse>(
            $"{NotificationsRoute}/unread-count");
        Assert.Equal(0, afterUnread!.UnreadCount);
    }

    [Fact]
    public async Task DirectNotifications_RejectRequestsAboveRateLimit()
    {
        using var sender = await StudentAsync("RateSender");
        using var recipient = await StudentAsync("RateRecipient");

        for (var i = 0; i < 10; i++)
        {
            using var response = await sender.Client
                .PostAsJsonAsync(NotificationsRoute, new
                {
                    recipientUserId = recipient.Id,
                    title = $"Notification {i}",
                    message = "Rate limit regression test"
                });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var rejected = await sender.Client
            .PostAsJsonAsync(NotificationsRoute, new
            {
                recipientUserId = recipient.Id,
                title = "Rejected notification",
                message = "Should exceed the rate limit"
            });

        Assert.Equal(HttpStatusCode.TooManyRequests,
            rejected.StatusCode);

        var (_, code, _) =
            await BorrowlyWebApplicationFactory.ReadErrorAsync(rejected);

        Assert.Equal("RATE_LIMITED", code);
    }

    [Fact]
    public async Task NotificationRateLimit_IsIsolatedPerUser()
    {
        using var sender = await StudentAsync("LimitedSender");
        using var recipient = await StudentAsync("Recipient");
        using var other = await StudentAsync("OtherSender");

        for (var i = 0; i < 10; i++)
        {
            using var response = await sender.Client
                .PostAsJsonAsync(NotificationsRoute, new
                {
                    recipientUserId = recipient.Id,
                    title = $"Notification {i}",
                    message = "Rate limit regression test"
                });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var rejected = await sender.Client
            .PostAsJsonAsync(NotificationsRoute, new
            {
                recipientUserId = recipient.Id,
                title = "Rejected",
                message = "Limit reached"
            });

        Assert.Equal(HttpStatusCode.TooManyRequests,
            rejected.StatusCode);

        using var allowed = await other.Client
            .PostAsJsonAsync(NotificationsRoute, new
            {
                recipientUserId = recipient.Id,
                title = "Independent sender",
                message = "Other users remain unrestricted"
            });

        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
    }

    private async Task<Session> StudentAsync(string label)
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous,
            $"Notify {label}",
            $"notify-{Guid.NewGuid():N}@test.edu",
            $"+96179{Random.Shared.Next(100_000, 999_999)}");
        return new Session(
            auth.User.UserId,
            BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, auth.AccessToken));
    }

    private async Task<int> CreateEquipmentAsync(HttpClient ownerClient)
    {
        await using var db = factory.CreateDbContext();
        var categoryId = await db.Categories
            .Where(c => c.Name == "Books")
            .Select(c => c.CategoryId)
            .SingleAsync();

        var response = await ownerClient.PostAsJsonAsync(EquipmentRoute,
            new CreateEquipmentRequest
            {
                CategoryId = categoryId,
                Title = $"Notify-Book-{Guid.NewGuid():N}",
                Description = "Book for notification integration tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}
