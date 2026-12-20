using Microsoft.Extensions.Configuration;

namespace Borrowly.Api.Configuration;

/// <summary>
/// Loads key=value pairs from a local .env file and maps well-known Borrowly env variables
/// into ASP.NET Core configuration keys without overriding explicit OS environment variables.
/// </summary>
public static class DotEnvLoader
{
    private static readonly (string EnvKey, string ConfigKey)[] EnvMappings =
    [
        ("CONNECTION_STRING", "ConnectionStrings:DefaultConnection"),
        ("JWT_ISSUER", "Jwt:Issuer"),
        ("JWT_AUDIENCE", "Jwt:Audience"),
        ("JWT_SECRET_KEY", "Jwt:SecretKey"),
        ("JWT_ACCESS_TOKEN_EXPIRATION_MINUTES", "Jwt:AccessTokenExpirationMinutes"),
        ("JWT_VERIFICATION_CODE_PEPPER", "Jwt:VerificationCodePepper"),
        ("GOOGLE_CLIENT_ID", "GoogleAuth:ClientId"),
        ("SMTP_HOST", "Smtp:Host"),
        ("SMTP_PORT", "Smtp:Port"),
        ("SMTP_ENABLE_SSL", "Smtp:EnableSsl"),
        ("SMTP_USERNAME", "Smtp:Username"),
        ("SMTP_PASSWORD", "Smtp:Password"),
        ("SMTP_FROM_EMAIL", "Smtp:FromEmail"),
        ("SMTP_FROM_NAME", "Smtp:FromName"),
        ("AUTH_REFRESH_TOKEN_EXPIRY_DAYS", "AuthSecurity:RefreshTokenExpiryDays"),
        ("AUTH_VERIFICATION_CODE_EXPIRY_MINUTES", "AuthSecurity:VerificationCodeExpiryMinutes"),
        ("AUTH_VERIFICATION_MAX_ATTEMPTS", "AuthSecurity:VerificationMaxAttempts"),
        ("AUTH_VERIFICATION_RESEND_COOLDOWN_SECONDS", "AuthSecurity:VerificationResendCooldownSeconds"),
        ("AUTH_MAX_FAILED_LOGIN_ATTEMPTS", "AuthSecurity:MaxFailedLoginAttempts"),
        ("AUTH_LOCKOUT_MINUTES", "AuthSecurity:LockoutMinutes"),
        ("CORS_ALLOWED_ORIGINS", "Cors:AllowedOrigins")
    ];

    public static void Configure(WebApplicationBuilder builder)
    {
        var envFile = builder.Environment.IsDevelopment()
            ? FindDotEnvFile(builder.Environment.ContentRootPath)
            : null;
        if (envFile is not null)
        {
            LoadFileIntoProcessEnvironment(envFile);
        }

        var mappedValues = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var (envKey, configKey) in EnvMappings)
        {
            var value = Environment.GetEnvironmentVariable(envKey);
            if (!string.IsNullOrWhiteSpace(value) &&
                !value.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase))
            {
                mappedValues[configKey] = value;
            }
        }

        if (mappedValues.Count > 0)
        {
            builder.Configuration.AddInMemoryCollection(mappedValues);
        }
    }

    private static string? FindDotEnvFile(string startDirectory)
    {
        var dir = new DirectoryInfo(startDirectory);
        for (var i = 0; i < 6 && dir is not null; i++)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }

    private static void LoadFileIntoProcessEnvironment(string filePath)
    {
        foreach (var rawLine in File.ReadAllLines(filePath))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
                line = line[7..].Trim();

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
                continue;

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            if ((value.StartsWith('"') && value.EndsWith('"') && value.Length >= 2) ||
                (value.StartsWith('\'') && value.EndsWith('\'') && value.Length >= 2))
            {
                value = value[1..^1];
            }

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }
}
