using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Borrowing;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.EntityFrameworkCore;
using Borrowly.Infrastructure.Persistence;
using Borrowly.Domain.Entities;
using Borrowly.Application.Common.Exceptions;

namespace Borrowly.Api.IntegrationTests.Functional;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class HandoverReturnAndDisputeTests(BorrowlyWebApplicationFactory factory)
{
    private const string BorrowingRoute = "/api/v1/borrowing-requests";
    private const string EquipmentRoute = "/api/v1/equipment";
    private const string AdminDisputesRoute = "/api/admin/disputes";

    [Fact]
    public async Task FullLifecycle_DualHandoverAndDualReturn_TransitionsStatusAndEquipmentAvailability()
    {
        var (owner, borrower, equipmentId, requestId) = await SetupApprovedRequestAsync();

        // 1. Borrower confirms handover first -> still Approved, equipment still Available
        var bHandoverResp = await borrower.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null);
        Assert.Equal(HttpStatusCode.OK, bHandoverResp.StatusCode);
        var afterBorrowerHandover = (await bHandoverResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Approved", afterBorrowerHandover.Status);
        Assert.NotNull(afterBorrowerHandover.BorrowerHandoverConfirmedAt);
        Assert.Null(afterBorrowerHandover.OwnerHandoverConfirmedAt);
        Assert.Null(afterBorrowerHandover.HandoverCompletedAt);

        // Duplicate confirmation by borrower -> 409 Conflict
        var dupHandoverResp = await borrower.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, dupHandoverResp.StatusCode);

        // 2. Owner confirms handover -> HandedOver, equipment OnLoan
        var oHandoverResp = await owner.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null);
        Assert.Equal(HttpStatusCode.OK, oHandoverResp.StatusCode);
        var afterOwnerHandover = (await oHandoverResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("HandedOver", afterOwnerHandover.Status);
        Assert.NotNull(afterOwnerHandover.HandoverCompletedAt);
        Assert.Equal("OnLoan", afterOwnerHandover.EquipmentAvailabilityStatus);

        // 3. Owner confirms return first -> still HandedOver
        var oReturnResp = await owner.Client.PostAsync($"{BorrowingRoute}/{requestId}/return/confirm", null);
        Assert.Equal(HttpStatusCode.OK, oReturnResp.StatusCode);
        var afterOwnerReturn = (await oReturnResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("HandedOver", afterOwnerReturn.Status);
        Assert.NotNull(afterOwnerReturn.OwnerReturnConfirmedAt);
        Assert.Null(afterOwnerReturn.ReturnCompletedAt);

        // 4. Borrower confirms return -> Returned, equipment Available again
        var bReturnResp = await borrower.Client.PostAsync($"{BorrowingRoute}/{requestId}/return/confirm", null);
        Assert.Equal(HttpStatusCode.OK, bReturnResp.StatusCode);
        var afterBorrowerReturn = (await bReturnResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Returned", afterBorrowerReturn.Status);
        Assert.NotNull(afterBorrowerReturn.ReturnCompletedAt);
        Assert.Equal("Available", afterBorrowerReturn.EquipmentAvailabilityStatus);

        // Verify equipment endpoint reflects Available
        var eqResp = await borrower.Client.GetAsync($"{EquipmentRoute}/{equipmentId}");
        var eq = (await eqResp.Content.ReadFromJsonAsync<EquipmentResponse>())!;
        Assert.Equal("Available", eq.AvailabilityStatus);
    }

    [Fact]
    public async Task Handover_BlocksPendingRequestAndNonParticipants()
    {
        var (owner, borrower, _, requestId, outsider) = await SetupPendingRequestWithOutsiderAsync();

        // Pending request cannot be handed over -> 409 Conflict
        var pendingResp = await owner.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null);
        var (status, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(pendingResp);
        Assert.Equal((int)HttpStatusCode.Conflict, status);
        Assert.Equal("BORROWING_NOT_APPROVED", code);

        // Approve, then verify outsider gets 403 Forbidden
        Assert.Equal(HttpStatusCode.OK,
            (await owner.Client.PostAsJsonAsync($"{BorrowingRoute}/{requestId}/approve", new { approvedDurationDays = 4 })).StatusCode);

        var outsiderResp = await outsider.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null);
        Assert.Equal(HttpStatusCode.Forbidden, outsiderResp.StatusCode);

        // Borrower still able to confirm
        Assert.Equal(HttpStatusCode.OK,
            (await borrower.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null)).StatusCode);
    }

    [Fact]
    public async Task Dispute_BlocksReturnConfirmation_UntilAdminResolvesAndFinalizes()
    {
        var (owner, borrower, equipmentId, requestId) = await SetupHandedOverRequestAsync();

        // Owner opens a dispute
        var disputeResp = await owner.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/dispute",
            new { reason = "Lens cap is missing on return." });
        Assert.Equal(HttpStatusCode.OK, disputeResp.StatusCode);
        var disputed = (await disputeResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Open", disputed.DisputeStatus);
        Assert.Equal("Lens cap is missing on return.", disputed.DisputeReason);

        // Borrower cannot confirm return while dispute is open -> 409 Conflict
        var blockedReturn = await borrower.Client.PostAsync($"{BorrowingRoute}/{requestId}/return/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, blockedReturn.StatusCode);

        // Student cannot access admin disputes -> 403 Forbidden
        var studentAdminResp = await owner.Client.GetAsync(AdminDisputesRoute);
        Assert.Equal(HttpStatusCode.Forbidden, studentAdminResp.StatusCode);

        // Admin lists disputes and resolves + finalizes return
        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, admin.AccessToken);

        var listResp = await adminClient.GetAsync(AdminDisputesRoute);
        Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
        var list = (await listResp.Content.ReadFromJsonAsync<List<BorrowingResponse>>())!;
        Assert.Contains(list, d => d.RequestId == requestId && d.DisputeStatus == "Open");

        var resolveResp = await adminClient.PostAsJsonAsync(
            $"{AdminDisputesRoute}/{requestId}/resolve",
            new { resolutionNote = "Replacement cap provided by borrower.", finalizeReturn = true });
        Assert.Equal(HttpStatusCode.OK, resolveResp.StatusCode);
        var resolved = (await resolveResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Resolved", resolved.DisputeStatus);
        Assert.Equal("Returned", resolved.Status);
        Assert.Equal("Available", resolved.EquipmentAvailabilityStatus);
        Assert.NotNull(resolved.FinalizedByAdminId);

        // Equipment is Available again
        var eqResp = await owner.Client.GetAsync($"{EquipmentRoute}/{equipmentId}");
        var eq = (await eqResp.Content.ReadFromJsonAsync<EquipmentResponse>())!;
        Assert.Equal("Available", eq.AvailabilityStatus);
    }

    [Fact]
    public async Task Admin_ResolveWithoutFinalize_ThenSeparateFinalize_CompletesReturn()
    {
        var (owner, borrower, _, requestId) = await SetupHandedOverRequestAsync();

        Assert.Equal(HttpStatusCode.OK,
            (await borrower.Client.PostAsJsonAsync(
                $"{BorrowingRoute}/{requestId}/dispute",
                new { reason = "Battery charger cord frayed." })).StatusCode);

        using var anon = factory.CreateClient();
        var admin = await factory.LoginAsSeededAdminAsync(anon);
        using var adminClient = BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, admin.AccessToken);

        var resolveResp = await adminClient.PostAsJsonAsync(
            $"{AdminDisputesRoute}/{requestId}/resolve",
            new { resolutionNote = "Reviewed damage report.", finalizeReturn = false });
        Assert.Equal(HttpStatusCode.OK, resolveResp.StatusCode);
        var resolvedOnly = (await resolveResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Resolved", resolvedOnly.DisputeStatus);
        Assert.Equal("HandedOver", resolvedOnly.Status);
        Assert.Null(resolvedOnly.ReturnCompletedAt);

        var finalizeResp = await adminClient.PostAsync($"{AdminDisputesRoute}/{requestId}/finalize", null);
        Assert.Equal(HttpStatusCode.OK, finalizeResp.StatusCode);
        var finalized = (await finalizeResp.Content.ReadFromJsonAsync<BorrowingResponse>())!;
        Assert.Equal("Returned", finalized.Status);
        Assert.Equal("Available", finalized.EquipmentAvailabilityStatus);
        Assert.NotNull(finalized.ReturnCompletedAt);
        Assert.NotNull(finalized.FinalizedByAdminId);
    }

    [Fact]
    public async Task ConcurrentHandover_PreservesBothConfirmationsAfterRetry()
    {
        var (owner, borrower, _, requestId) =
            await SetupApprovedRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        var route = $"{BorrowingRoute}/{requestId}/handover/confirm";

        var responses = await Task.WhenAll(
            owner.Client.PostAsync(route, null),
            borrower.Client.PostAsync(route, null));

        Assert.All(responses, response =>
            Assert.Contains(response.StatusCode, new[]
            {
                HttpStatusCode.OK,
                HttpStatusCode.Conflict
            }));

        Assert.Contains(responses,
            response => response.StatusCode == HttpStatusCode.OK);

        if (responses[0].StatusCode == HttpStatusCode.Conflict)
        {
            Assert.Equal(HttpStatusCode.OK,
                (await owner.Client.PostAsync(route, null)).StatusCode);
        }

        if (responses[1].StatusCode == HttpStatusCode.Conflict)
        {
            Assert.Equal(HttpStatusCode.OK,
                (await borrower.Client.PostAsync(route, null)).StatusCode);
        }

        await using var db = factory.CreateDbContext();

        var persisted = await db.BorrowingRequests
            .AsNoTracking()
            .Include(r => r.HandoverRecord)
            .Include(r => r.Equipment)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal("HandedOver", persisted.Status.ToString());
        Assert.Equal("OnLoan",
            persisted.Equipment.AvailabilityStatus.ToString());

        Assert.NotNull(persisted.HandoverRecord);
        Assert.NotNull(persisted.HandoverRecord!.OwnerConfirmedAt);
        Assert.NotNull(persisted.HandoverRecord.BorrowerConfirmedAt);
        Assert.NotNull(persisted.HandoverRecord.CompletedAt);
    }

    [Fact]
    public async Task ConcurrentReturn_PreservesBothConfirmationsAfterRetry()
    {
        var (owner, borrower, _, requestId) =
            await SetupHandedOverRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        var route = $"{BorrowingRoute}/{requestId}/return/confirm";

        var responses = await Task.WhenAll(
            owner.Client.PostAsync(route, null),
            borrower.Client.PostAsync(route, null));

        Assert.All(responses, response =>
            Assert.Contains(response.StatusCode, new[]
            {
                HttpStatusCode.OK,
                HttpStatusCode.Conflict
            }));

        Assert.Contains(responses,
            response => response.StatusCode == HttpStatusCode.OK);

        if (responses[0].StatusCode == HttpStatusCode.Conflict)
        {
            Assert.Equal(HttpStatusCode.OK,
                (await owner.Client.PostAsync(route, null)).StatusCode);
        }

        if (responses[1].StatusCode == HttpStatusCode.Conflict)
        {
            Assert.Equal(HttpStatusCode.OK,
                (await borrower.Client.PostAsync(route, null)).StatusCode);
        }

        await using var db = factory.CreateDbContext();

        var persisted = await db.BorrowingRequests
            .AsNoTracking()
            .Include(r => r.ReturnRecord)
            .Include(r => r.Equipment)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal("Returned", persisted.Status.ToString());
        Assert.Equal("Available",
            persisted.Equipment.AvailabilityStatus.ToString());

        Assert.NotNull(persisted.ReturnRecord);
        Assert.NotNull(persisted.ReturnRecord!.OwnerConfirmedAt);
        Assert.NotNull(persisted.ReturnRecord.BorrowerConfirmedAt);
        Assert.NotNull(persisted.ReturnRecord.CompletedAt);
    }

    [Fact]
    public async Task ConcurrentDisputes_OnlyOneSubmissionSucceeds()
    {
        var (owner, borrower, _, requestId) =
            await SetupHandedOverRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        var route = $"{BorrowingRoute}/{requestId}/dispute";

        var responses = await Task.WhenAll(
            owner.Client.PostAsJsonAsync(route,
                new { reason = "Owner reported damage." }),
            borrower.Client.PostAsJsonAsync(route,
                new { reason = "Borrower reported an issue." }));

        Assert.Single(responses,
            response => response.StatusCode == HttpStatusCode.OK);

        Assert.Single(responses,
            response => response.StatusCode == HttpStatusCode.Conflict);

        await using var db = factory.CreateDbContext();

        var persisted = await db.BorrowingRequests
            .AsNoTracking()
            .Include(r => r.ReturnRecord)
            .Include(r => r.Equipment)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal("HandedOver", persisted.Status.ToString());
        Assert.Equal("OnLoan",
            persisted.Equipment.AvailabilityStatus.ToString());

        Assert.NotNull(persisted.ReturnRecord);
        Assert.Equal("Open",
            persisted.ReturnRecord!.DisputeStatus.ToString());

        var expectedReason =
            responses[0].StatusCode == HttpStatusCode.OK
                ? "Owner reported damage."
                : "Borrower reported an issue.";

        Assert.Equal(expectedReason,
            persisted.ReturnRecord.DisputeReason);

        Assert.Null(persisted.ReturnRecord.CompletedAt);
    }

    [Fact]
    public async Task ConcurrentFinalReturnAndDispute_CannotBothSucceed()
    {
        var (owner, borrower, _, requestId) =
            await SetupHandedOverRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        var returnRoute =
            $"{BorrowingRoute}/{requestId}/return/confirm";

        var disputeRoute =
            $"{BorrowingRoute}/{requestId}/dispute";

        // Establish the first return confirmation.
        Assert.Equal(HttpStatusCode.OK,
            (await owner.Client.PostAsync(returnRoute, null)).StatusCode);

        // Race the final confirmation against a dispute.
        var responses = await Task.WhenAll(
            borrower.Client.PostAsync(returnRoute, null),
            owner.Client.PostAsJsonAsync(disputeRoute,
                new { reason = "Equipment condition disputed." }));

        Assert.Single(responses,
            response => response.StatusCode == HttpStatusCode.OK);

        Assert.Single(responses,
            response => response.StatusCode == HttpStatusCode.Conflict);

        await using var db = factory.CreateDbContext();

        var persisted = await db.BorrowingRequests
            .AsNoTracking()
            .Include(r => r.ReturnRecord)
            .Include(r => r.Equipment)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.NotNull(persisted.ReturnRecord);

        if (responses[0].StatusCode == HttpStatusCode.OK)
        {
            Assert.Equal("Returned", persisted.Status.ToString());
            Assert.Equal("Available",
                persisted.Equipment.AvailabilityStatus.ToString());

            Assert.Equal("None",
                persisted.ReturnRecord!.DisputeStatus.ToString());

            Assert.NotNull(persisted.ReturnRecord.CompletedAt);
        }
        else
        {
            Assert.Equal("HandedOver", persisted.Status.ToString());
            Assert.Equal("OnLoan",
                persisted.Equipment.AvailabilityStatus.ToString());

            Assert.Equal("Open",
                persisted.ReturnRecord!.DisputeStatus.ToString());

            Assert.Null(persisted.ReturnRecord.CompletedAt);
            Assert.Null(persisted.ReturnRecord.BorrowerConfirmedAt);

            Assert.Equal(HttpStatusCode.Conflict,
                (await borrower.Client.PostAsync(
                    returnRoute, null)).StatusCode);
        }
    }

    [Fact]
    public async Task StaleHandover_CannotInsertConflictingRecord()
    {
        var (owner, borrower, _, requestId) =
            await SetupApprovedRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        await using var firstDb = factory.CreateDbContext();
        await using var staleDb = factory.CreateDbContext();

        var firstRequest = await firstDb.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId);

        var staleRequest = await staleDb.BorrowingRequests
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal(firstRequest.RowVersion,
            staleRequest.RowVersion);

        var originalVersion = firstRequest.RowVersion.ToArray();

        var firstRecord = new HandoverRecord(requestId);
        firstRecord.ConfirmByOwner();

        var staleRecord = new HandoverRecord(requestId);
        staleRecord.ConfirmByBorrower();

        firstDb.Add(firstRecord);
        staleDb.Add(staleRecord);

        await new UnitOfWork(firstDb).SaveChangesAsync();

        Assert.False(originalVersion.SequenceEqual(
            firstRequest.RowVersion));

        var exception = await Record.ExceptionAsync(async () =>
        {
            await new UnitOfWork(staleDb).SaveChangesAsync();
        });

        Assert.True(
            exception is DbUpdateConcurrencyException
                or ConflictException,
            $"Expected concurrency conflict, received: {exception}");

        await using var verificationDb =
            factory.CreateDbContext();

        var persisted = await verificationDb.BorrowingRequests
            .AsNoTracking()
            .Include(r => r.HandoverRecord)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal("Approved", persisted.Status.ToString());
        Assert.NotNull(persisted.HandoverRecord);
        Assert.NotNull(persisted.HandoverRecord!.OwnerConfirmedAt);
        Assert.Null(persisted.HandoverRecord.BorrowerConfirmedAt);
        Assert.Null(persisted.HandoverRecord.CompletedAt);
    }

    [Fact]
    public async Task StaleReturn_CannotBypassNewlyOpenedDispute()
    {
        var (owner, borrower, _, requestId) =
            await SetupHandedOverRequestAsync();

        using var ownerSession = owner;
        using var borrowerSession = borrower;

        var route = $"{BorrowingRoute}/{requestId}/return/confirm";

        Assert.Equal(HttpStatusCode.OK,
            (await owner.Client.PostAsync(route, null)).StatusCode);

        await using var firstDb = factory.CreateDbContext();
        await using var staleDb = factory.CreateDbContext();

        var firstRequest = await firstDb.BorrowingRequests
            .Include(r => r.ReturnRecord)
            .SingleAsync(r => r.RequestId == requestId);

        var staleRequest = await staleDb.BorrowingRequests
            .Include(r => r.ReturnRecord)
            .Include(r => r.Equipment)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal(firstRequest.RowVersion,
            staleRequest.RowVersion);

        var originalVersion = firstRequest.RowVersion.ToArray();

        firstRequest.ReturnRecord!.OpenDispute(
            "Equipment condition disputed.");

        staleRequest.ReturnRecord!.ConfirmByBorrower();
        staleRequest.MarkAsReturned();
        staleRequest.Equipment.MarkAsAvailable();

        await new UnitOfWork(firstDb).SaveChangesAsync();

        Assert.False(originalVersion.SequenceEqual(
            firstRequest.RowVersion));

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            async () =>
            {
                await new UnitOfWork(staleDb).SaveChangesAsync();
            });

        await using var verificationDb =
            factory.CreateDbContext();

        var persisted = await verificationDb.BorrowingRequests
            .AsNoTracking()
            .Include(r => r.ReturnRecord)
            .Include(r => r.Equipment)
            .SingleAsync(r => r.RequestId == requestId);

        Assert.Equal("HandedOver", persisted.Status.ToString());
        Assert.Equal("OnLoan",
            persisted.Equipment.AvailabilityStatus.ToString());

        Assert.NotNull(persisted.ReturnRecord);
        Assert.Equal("Open",
            persisted.ReturnRecord!.DisputeStatus.ToString());

        Assert.Equal("Equipment condition disputed.",
            persisted.ReturnRecord.DisputeReason);

        Assert.NotNull(persisted.ReturnRecord.OwnerConfirmedAt);
        Assert.Null(persisted.ReturnRecord.BorrowerConfirmedAt);
        Assert.Null(persisted.ReturnRecord.CompletedAt);
    }

    private async Task<(Session owner, Session borrower, int equipmentId, int requestId, Session outsider)>
        SetupPendingRequestWithOutsiderAsync()
    {
        var owner = await StudentAsync();
        var borrower = await StudentAsync();
        var outsider = await StudentAsync();
        var equipmentId = await CreateEquipmentAsync(owner.Client, "Books");

        var createReq = await borrower.Client.PostAsJsonAsync(BorrowingRoute, new
        {
            equipmentId,
            durationDays = 5
        });
        createReq.EnsureSuccessStatusCode();
        var req = (await createReq.Content.ReadFromJsonAsync<BorrowingResponse>())!;

        return (owner, borrower, equipmentId, req.RequestId, outsider);
    }

    private async Task<(Session owner, Session borrower, int equipmentId, int requestId)>
        SetupApprovedRequestAsync()
    {
        var (owner, borrower, equipmentId, requestId, _) = await SetupPendingRequestWithOutsiderAsync();
        var approve = await owner.Client.PostAsJsonAsync(
            $"{BorrowingRoute}/{requestId}/approve",
            new { approvedDurationDays = 5 });
        approve.EnsureSuccessStatusCode();
        return (owner, borrower, equipmentId, requestId);
    }

    private async Task<(Session owner, Session borrower, int equipmentId, int requestId)>
        SetupHandedOverRequestAsync()
    {
        var (owner, borrower, equipmentId, requestId) = await SetupApprovedRequestAsync();
        (await borrower.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null)).EnsureSuccessStatusCode();
        (await owner.Client.PostAsync($"{BorrowingRoute}/{requestId}/handover/confirm", null)).EnsureSuccessStatusCode();
        return (owner, borrower, equipmentId, requestId);
    }

    private async Task<Session> StudentAsync()
    {
        using var anonymous = factory.CreateClient();
        var auth = await factory.RegisterVerifyAndLoginAsync(
            anonymous,
            "MVP Lifecycle Student",
            $"mvp-{Guid.NewGuid():N}@test.edu",
            $"+96179{Random.Shared.Next(100_000, 999_999)}");
        return new Session(
            auth.User.UserId,
            BorrowlyWebApplicationFactory.CreateAuthorizedClient(factory, auth.AccessToken));
    }

    private async Task<int> CreateEquipmentAsync(HttpClient ownerClient, string categoryName)
    {
        await using var db = factory.CreateDbContext();
        var categoryId = await db.Categories
            .Where(c => c.Name == categoryName)
            .Select(c => c.CategoryId)
            .SingleAsync();

        var response = await ownerClient.PostAsJsonAsync(EquipmentRoute,
            new CreateEquipmentRequest
            {
                CategoryId = categoryId,
                Title = $"MVP-Tripod-{Guid.NewGuid():N}",
                Description = "Carbon fiber tripod for MVP lifecycle tests."
            });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EquipmentResponse>())!.EquipmentId;
    }

    private sealed record Session(int Id, HttpClient Client) : IDisposable
    {
        public void Dispose() => Client.Dispose();
    }
}
