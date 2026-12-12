using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Borrowly.Api.Hubs;

[Authorize]
public sealed class NotificationHub : AuthenticatedHub
{
}
