using System.Security.Claims;
using Borrowly.Api.Services;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Infrastructure.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Borrowly.Api.Hubs;

public abstract class AuthenticatedHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var services = Context.GetHttpContext()!.RequestServices;
        var registry = services.GetRequiredService<RealtimeSessionRegistry>();

        if (!int.TryParse(
            Context.User?.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId))
        {
            Context.Abort();
            return;
        }

        registry.Register(userId, Context);

        try
        {
            using var scope = services.CreateScope();

            var repository = scope.ServiceProvider
                .GetRequiredService<IUserRepository>();

            var user = await repository.GetActiveByIdAsync(
                userId, Context.ConnectionAborted);

            var stamp = Context.User?.FindFirstValue(
                JwtTokenService.SecurityStampClaimType);

            if (user is null ||
                user.IsSuspended ||
                !user.IsEmailVerified ||
                string.IsNullOrWhiteSpace(stamp) ||
                !string.Equals(user.SecurityStamp, stamp,
                    StringComparison.Ordinal))
            {
                registry.Remove(Context.ConnectionId);
                Context.Abort();
                return;
            }

            await base.OnConnectedAsync();
        }
        catch
        {
            registry.Remove(Context.ConnectionId);
            Context.Abort();
            throw;
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Context.GetHttpContext()?.RequestServices
            .GetRequiredService<RealtimeSessionRegistry>()
            .Remove(Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }
}