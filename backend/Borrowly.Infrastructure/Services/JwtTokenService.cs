using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.Common.Settings;
using Borrowly.Domain.Entities;
using Borrowly.Infrastructure.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Borrowly.Infrastructure.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    public const string SecurityStampClaimType = "security_stamp";

    private readonly JwtOptions _jwtOptions;
    private readonly AuthSecurityOptions _securityOptions;
    private readonly IDateTimeProvider _dateTimeProvider;

    public JwtTokenService(
        IOptions<JwtOptions> jwtOptions,
        IOptions<AuthSecurityOptions> securityOptions,
        IDateTimeProvider dateTimeProvider)
    {
        _jwtOptions = jwtOptions.Value;
        _securityOptions = securityOptions.Value;
        _dateTimeProvider = dateTimeProvider;
    }

    public (string AccessToken, DateTime ExpiresAt) GenerateAccessToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var keyBytes = GetSigningKeyBytes();
        var signingKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var now = _dateTimeProvider.UtcNow;
        var expiresAt = now.AddMinutes(_jwtOptions.AccessTokenExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(SecurityStampClaimType, user.SecurityStamp),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var serialized = new JwtSecurityTokenHandler().WriteToken(token);
        return (serialized, expiresAt);
    }

    public (string RawToken, string TokenHash, DateTime ExpiresAt) GenerateRefreshToken(DateTime utcNow)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = Base64UrlEncoder.Encode(randomBytes);
        var tokenHash = HashToken(rawToken);
        var expiresAt = utcNow.AddDays(_securityOptions.RefreshTokenExpiryDays);

        return (rawToken, tokenHash, expiresAt);
    }

    public string HashToken(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            throw new ArgumentException("Token cannot be empty.", nameof(rawToken));

        var bytes = Encoding.UTF8.GetBytes(rawToken);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexStringLower(hash);
    }

    public string GenerateNumericVerificationCode(int digits = 6)
    {
        if (digits is < 4 or > 9)
            throw new ArgumentOutOfRangeException(nameof(digits), "Verification code digits must be between 4 and 9.");

        var maxExclusive = (int)Math.Pow(10, digits);
        return RandomNumberGenerator.GetInt32(0, maxExclusive).ToString($"D{digits}");
    }

    public string HashVerificationCode(string rawCode, int userId)
    {
        if (string.IsNullOrWhiteSpace(rawCode))
            throw new ArgumentException("Verification code is required.", nameof(rawCode));

        var pepperSource = !string.IsNullOrWhiteSpace(_jwtOptions.VerificationCodePepper)
            ? _jwtOptions.VerificationCodePepper
            : _jwtOptions.SecretKey;

        if (string.IsNullOrWhiteSpace(pepperSource))
            throw new InvalidOperationException("Jwt:SecretKey or Jwt:VerificationCodePepper must be configured.");

        var keyBytes = Encoding.UTF8.GetBytes(pepperSource);
        var payloadBytes = Encoding.UTF8.GetBytes($"{userId}:{rawCode.Trim()}");

        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(payloadBytes);
        return Convert.ToHexStringLower(hash);
    }

    private byte[] GetSigningKeyBytes()
    {
        if (string.IsNullOrWhiteSpace(_jwtOptions.SecretKey) ||
            _jwtOptions.SecretKey.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "JWT SecretKey is not configured. Set JWT_SECRET_KEY in .env or Jwt:SecretKey in configuration.");
        }

        var bytes = Encoding.UTF8.GetBytes(_jwtOptions.SecretKey);
        if (bytes.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT SecretKey must be at least 32 bytes (256 bits) long for HMAC-SHA256 signing.");
        }

        return bytes;
    }
}
