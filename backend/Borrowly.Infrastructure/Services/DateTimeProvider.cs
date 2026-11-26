using Borrowly.Application.Common.Interfaces;

namespace Borrowly.Infrastructure.Services;

public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
