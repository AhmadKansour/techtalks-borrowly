using System.Threading.RateLimiting;

namespace Borrowly.Api.Services;

public sealed class MessagingRateLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<(int UserId, string Operation)> _limiter =
        PartitionedRateLimiter.Create<(int UserId, string Operation), (int UserId, string Operation)>(
            key => RateLimitPartition.GetSlidingWindowLimiter(
                key,
                partition => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = partition.Operation switch
                    {
                        "chat" => 30,
                        "notification" => 10,
                        "review" => 5,
                        "broadcast" => 3,
                        _ => 10
                    },
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));

    public bool TryAcquire(int userId, string operation)
    {
        using var lease = _limiter.AttemptAcquire(
            (userId, operation));

        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}