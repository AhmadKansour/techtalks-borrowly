using Borrowly.Application.Common.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Borrowly.Api.Services;

public sealed class RealtimeSessionRegistry : IRealtimeSessionRevoker
{
    private readonly object _gate = new();

    private readonly Dictionary<string, (int UserId, HubCallerContext Context)>
        _connections = new();

    public void Register(int userId, HubCallerContext context)
    {
        lock (_gate)
        {
            _connections[context.ConnectionId] = (userId, context);
        }
    }

    public void Remove(string connectionId)
    {
        lock (_gate)
        {
            _connections.Remove(connectionId);
        }
    }

    public void Revoke(int userId)
    {
        HubCallerContext[] connections;

        lock (_gate)
        {
            connections = _connections.Values
                .Where(c => c.UserId == userId)
                .Select(c => c.Context)
                .ToArray();

            foreach (var connection in connections)
                _connections.Remove(connection.ConnectionId);
        }

        foreach (var connection in connections)
            connection.Abort();
    }
}