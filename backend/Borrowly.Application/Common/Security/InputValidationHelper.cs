using System.Net.Mail;
using Borrowly.Application.Common.Exceptions;

namespace Borrowly.Application.Common.Security;

public static class InputValidationHelper
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    private static readonly HashSet<string> CommonBreachedPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password1",
        "Password123",
        "Password123!",
        "Passw0rd1",
        "Qwerty123",
        "Qwerty1234",
        "Welcome123",
        "Admin123",
        "Admin1234",
        "12345678Aa",
        "Aa123456",
        "Abcd1234",
        "Changeme123",
        "Borrowly123",
        "Letmein123"
    };

    public static string NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainValidationException("Email address is required.", "EMAIL_REQUIRED");

        var trimmed = email.Trim();

        if (trimmed.Length > 254)
            throw new DomainValidationException("Email address cannot exceed 254 characters.", "EMAIL_TOO_LONG");

        try
        {
            var address = new MailAddress(trimmed);
            if (!string.Equals(address.Address, trimmed, StringComparison.OrdinalIgnoreCase))
                throw new DomainValidationException("Please provide a valid email address.", "INVALID_EMAIL");
        }
        catch (FormatException)
        {
            throw new DomainValidationException("Please provide a valid email address.", "INVALID_EMAIL");
        }

        return trimmed.ToLowerInvariant();
    }

    public static string NormalizePhoneNumber(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            throw new DomainValidationException("Phone number is required.", "PHONE_REQUIRED");

        var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

        if (digits.Length < 7 || digits.Length > 15)
            throw new DomainValidationException(
                "Phone number must contain between 7 and 15 digits.",
                "INVALID_PHONE");

        return digits;
    }

    public static void ValidatePasswordStrength(
        string? password,
        string? email = null,
        string? fullName = null)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new DomainValidationException("Password is required.", "PASSWORD_REQUIRED");

        if (password.Length < MinPasswordLength)
            throw new DomainValidationException(
                $"Password must be at least {MinPasswordLength} characters long.",
                "PASSWORD_TOO_SHORT");

        if (password.Length > MaxPasswordLength)
            throw new DomainValidationException(
                $"Password cannot exceed {MaxPasswordLength} characters.",
                "PASSWORD_TOO_LONG");

        bool hasUpper = false;
        bool hasLower = false;
        bool hasDigit = false;

        foreach (var ch in password)
        {
            if (char.IsUpper(ch)) hasUpper = true;
            else if (char.IsLower(ch)) hasLower = true;
            else if (char.IsDigit(ch)) hasDigit = true;
        }

        if (!hasUpper || !hasLower || !hasDigit)
            throw new DomainValidationException(
                "Password must contain at least one uppercase letter, one lowercase letter, and one digit.",
                "WEAK_PASSWORD");

        if (CommonBreachedPasswords.Contains(password.Trim()))
            throw new DomainValidationException(
                "This password is too common and appears in known password breach lists. Please choose a stronger password.",
                "COMMON_PASSWORD_REJECTED");

        if (!string.IsNullOrWhiteSpace(email))
        {
            var localPart = email.Split('@')[0].Trim();
            if (localPart.Length >= 4 &&
                password.Contains(localPart, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainValidationException(
                    "Password must not contain your email address.",
                    "PASSWORD_CONTAINS_PERSONAL_INFO");
            }
        }

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            var tokens = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var token in tokens)
            {
                if (token.Length >= 4 &&
                    password.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DomainValidationException(
                        "Password must not contain your name.",
                        "PASSWORD_CONTAINS_PERSONAL_INFO");
                }
            }
        }
    }
}
