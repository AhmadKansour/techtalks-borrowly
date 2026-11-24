using System.Net.Mail;
using Borrowly.Application.Common.Exceptions;

namespace Borrowly.Application.Common.Security;

public static class InputValidationHelper
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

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

    public static void ValidatePasswordStrength(string? password)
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
    }
}
