namespace Borrowly.Infrastructure.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Borrowly.Api";

    public string Audience { get; set; } = "Borrowly.Client";

    public string SecretKey { get; set; } = string.Empty;

    public int AccessTokenExpirationMinutes { get; set; } = 15;

    public string? VerificationCodePepper { get; set; }
}
