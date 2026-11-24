using Borrowly.Domain.Entities;
using Borrowly.Domain.Enums;

namespace Borrowly.Application.Common.Interfaces;

public interface IEmailVerificationCodeRepository
{
    Task<EmailVerificationCode?> GetLatestActiveCodeAsync(
        int userId,
        VerificationPurpose purpose,
        CancellationToken ct = default);

    Task<IReadOnlyList<EmailVerificationCode>> GetActiveCodesAsync(
        int userId,
        VerificationPurpose purpose,
        CancellationToken ct = default);

    Task<EmailVerificationCode?> GetLatestCodeCreatedAfterAsync(
        int userId,
        VerificationPurpose purpose,
        DateTime afterUtc,
        CancellationToken ct = default);

    Task AddAsync(EmailVerificationCode code, CancellationToken ct = default);
}
