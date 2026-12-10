namespace Borrowly.Application.Common.Interfaces;

public interface INotificationPublisher
{
    Task PublishAsync(
        int recipientUserId,
        CancellationToken ct = default);
}
