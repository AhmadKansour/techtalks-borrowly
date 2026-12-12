using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Chat;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class BorrowingChatIntegrationTests(BorrowlyWebApplicationFactory factory)
{
    private const string BorrowingRoute = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";
    private const string AdminChatsRoute = "/api/admin/chats";

    [Fact]
    public async Task Participants_CanExchangeMessages_WhileOutsidersAndUnflaggedAdminsAreBlocked()
    {
        var (owner, borrower, outsider, requestId) = await SetupBorrowingAsync();

        // Borrower sends a message
        var msgResp = await borrower.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/chat/messages",
            new { content = "Hi! Can I pick this up at 3 PM?" });
        Assert.Equal(HttpStatusCode.Created, msgResp.StatusCode);
        var msg = (await msgResp.Content.ReadFromJsonAsync<ChatMessageResponse>())!;
        Assert.Equal("Hi! Can I pick this up at 3 PM?", msg.Content);

        // Owner reads the chat and replies
        var chatResp = await owner.Client.GetFromJsonAsync<BorrowingChatResponse>(
            $"{BorrowingRoute}/{requestId}/chat");
        Assert.NotNull(chatResp);
        Assert.Single(chatResp.Messages);

        var replyResp = await owner.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/chat/messages",
            new { content = "Yes, meet at the library entrance." });
        Assert.Equal(HttpStatusCode.Created, replyResp.StatusCode);

        // Outsider student gets 403 Forbidden
        var outsiderResp = await outsider.Client.GetAsync($"{BorrowingRoute}/{requestId}/chat");
        Assert.Equal(HttpStatusCode.Forbidden, outsiderResp.StatusCode);

        // Admin CANNOT view chat before a participant requests review -> 403 Forbidden
        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, admin.AccessToken);

        var unflaggedAdminView = await adminClient.GetAsync($"{AdminChatsRoute}/{requestId}");
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(unflaggedAdminView);
        Assert.Equal((int)HttpStatusCode.Forbidden, status);
        Assert.Equal("CHAT_REVIEW_NOT_REQUESTED", code);
    }

    [Fact]
    public async Task FlaggedChat_CanBeViewedBlockedAndDeletedByAdmin()
    {
        var (owner, borrower, _, requestId) = await SetupBorrowingAsync();

        (await borrower.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/chat/messages",
            new { content = "Initial message before report." })).EnsureSuccessStatusCode();

        // Owner requests admin review
        var reportResp = await owner.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/chat/report",
            new { reason = "User is sending inappropriate messages." });
        Assert.Equal(HttpStatusCode.OK, reportResp.StatusCode);
        var reported = (await reportResp.Content.ReadFromJsonAsync<BorrowingChatResponse>())!;
        Assert.True(reported.IsAdminReviewRequested);

        // Admin sees it in flagged list and can read transcript
        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, admin.AccessToken);

        var list = await adminClient.GetFromJsonAsync<List<AdminFlaggedChatSummaryResponse>>(AdminChatsRoute);
        Assert.NotNull(list);
        Assert.Contains(list, c => c.RequestId == requestId && !c.IsBlocked);

        var transcript = await adminClient.GetFromJsonAsync<BorrowingChatResponse>($"{AdminChatsRoute}/{requestId}");
        Assert.NotNull(transcript);
        Assert.Single(transcript.Messages);

        // Admin blocks/stops the chat
        var blockResp = await adminClient.PostAsJsonAsync(
            $"{AdminChatsRoute}/{requestId}/block",
            new { reason = "Policy violation confirmed." });
        Assert.Equal(HttpStatusCode.OK, blockResp.StatusCode);
        var blocked = (await blockResp.Content.ReadFromJsonAsync<BorrowingChatResponse>())!;
        Assert.True(blocked.IsBlocked);

        // Participants can no longer send messages -> 409 Conflict (CHAT_BLOCKED)
        var blockedSend = await borrower.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/chat/messages",
            new { content = "Trying to message after block." });
        var (bStatus, bCode, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(blockedSend);
        Assert.Equal((int)HttpStatusCode.Conflict, bStatus);
        Assert.Equal("CHAT_BLOCKED", bCode);

        // Admin deletes the chat
        var deleteResp = await adminClient.DeleteAsync($"{AdminChatsRoute}/{requestId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        // Chat is marked deleted and messages are cleared
        var afterDeleteChat = await owner.Client.GetFromJsonAsync<BorrowingChatResponse>(
            $"{BorrowingRoute}/{requestId}/chat");
        Assert.NotNull(afterDeleteChat);
        Assert.True(afterDeleteChat.IsDeleted);
        Assert.Empty(afterDeleteChat.Messages);
    }

    [Fact]
    public async Task ConcurrentFirstMessages_AreBothPersisted()
    {
        var (owner, borrower, outsider, requestId) =
            await SetupBorrowingAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;
        using var outsiderSession = outsider;

        var route = $"{BorrowingRoute}/{requestId}/chat/messages";

        var responses = await Task.WhenAll(
            owner.Client.PostAsJsonAsync(route,
                new { content = "Concurrent owner message" }),
            borrower.Client.PostAsJsonAsync(route,
                new { content = "Concurrent borrower message" }));

        Assert.All(responses, response =>
            Assert.Equal(HttpStatusCode.Created, response.StatusCode));

        var chat = await owner.Client
            .GetFromJsonAsync<BorrowingChatResponse>(
                $"{BorrowingRoute}/{requestId}/chat");

        Assert.NotNull(chat);
        Assert.Equal(2, chat.Messages.Count);
        Assert.Contains(chat.Messages,
            m => m.Content == "Concurrent owner message");
        Assert.Contains(chat.Messages,
            m => m.Content == "Concurrent borrower message");

        await using var db = factory.CreateDbContext();

        Assert.Equal(1, await db.BorrowingChats
            .CountAsync(c => c.RequestId == requestId));
    }

    [Fact]
    public async Task ChatMessages_RejectRequestsAboveRateLimit()
    {
        var (owner, borrower, outsider, requestId) =
            await SetupBorrowingAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;
        using var outsiderSession = outsider;

        var route = $"{BorrowingRoute}/{requestId}/chat/messages";

        for (var i = 0; i < 30; i++)
        {
            using var response = await borrower.Client
                .PostAsJsonAsync(route,
                    new { content = $"Message {i}" });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var rejected = await borrower.Client
            .PostAsJsonAsync(route,
                new { content = "Rate limited message" });

        Assert.Equal(HttpStatusCode.TooManyRequests,
            rejected.StatusCode);

        var (_, code, _) =
            await BorrowlyWebApplicationFactory.ReadErrorAsync(rejected);

        Assert.Equal("RATE_LIMITED", code);
    }

    [Fact]
    public async Task ChatRateLimit_IsIsolatedPerUser()
    {
        var (owner, borrower, outsider, requestId) =
            await SetupBorrowingAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;
        using var outsiderSession = outsider;

        var route = $"{BorrowingRoute}/{requestId}/chat/messages";

        for (var i = 0; i < 30; i++)
        {
            using var response = await borrower.Client
                .PostAsJsonAsync(route,
                    new { content = $"Borrower message {i}" });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var rejected = await borrower.Client
            .PostAsJsonAsync(route,
                new { content = "Rejected borrower message" });

        Assert.Equal(HttpStatusCode.TooManyRequests,
            rejected.StatusCode);

        using var allowed = await owner.Client
            .PostAsJsonAsync(route,
                new { content = "Owner remains unrestricted" });

        Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
    }

    private async Task<(Session owner, Session borrower, Session outsider, int requestId)> SetupBorrowingAsync()
    {
        var owner = await StudentAsync("Owner");
        var borrower = await StudentAsync("Borrower");
        var outsider = await StudentAsync("Outsider");
        var equipmentId = await CreateEquipmentAsync(owner.Client);

        var createReq = await borrower.Client.PostAsJsonAsync(BorrowingRoute, new
        {
            equipmentId,
            durationDays = 3
        });
        createReq.EnsureSuccessStatusCode();
        var req = (await createReq.Content.ReadFromJsonAsync<BorrowingResponse>())!;

        return (owner, borrower, outsider, req.RequestId);
    }

    private async Task<Session> StudentAsync(string label)
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous,
            $"Chat {label}",
            $"chat-{Guid.NewGuid():N}@test.edu",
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
                Title = $"Chat-Item-{Guid.NewGuid():N}",
                Description = "Item for chat integration tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}
