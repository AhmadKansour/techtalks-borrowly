
using System.Net.Mail;
using Borrowly.Domain.Common;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents a Borrowly platform user.
/// Encapsulates account data and suspension business rules.
/// </summary>
public class User : IAuditableEntity
{
    public int UserId { get; private set; }

    public string FullName { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public string PhoneNumber { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public bool IsSuspended { get; private set; }

    public string? SuspensionReason { get; private set; }

    public DateTime? SuspendedAt { get; private set; }

    public int? SuspendedByUserId { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public User? SuspendedBy { get; private set; }

    public ICollection<Equipment> Equipments { get; private set; }
        = new List<Equipment>();

    // Required by EF Core
    protected User() { }

    public User(
        string fullName,
        string email,
        string passwordHash,
        string phoneNumber,
        UserRole role)
    {
        FullName = NormalizeRequired(
            fullName, 100, nameof(fullName));

        Email = NormalizeEmail(email);

        PasswordHash = NormalizeRequired(
            passwordHash, 255, nameof(passwordHash));

        PhoneNumber = NormalizePhoneNumber(phoneNumber);

        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role));

        Role = role;
        IsSuspended = false;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Suspends this account when the acting user is an administrator.
    /// </summary>
    public void Suspend(User administrator, string reason)
    {
        ArgumentNullException.ThrowIfNull(administrator);

        if (administrator.Role != UserRole.Admin)
            throw new InvalidOperationException(
                "Only administrators can suspend users.");

        if (Role == UserRole.Admin)
            throw new InvalidOperationException(
                "Administrator accounts cannot be suspended.");

        if (IsSuspended)
            throw new InvalidOperationException(
                "This account is already suspended.");

        if (administrator.UserId == UserId && UserId != 0)
            throw new InvalidOperationException(
                "An administrator cannot suspend their own account.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException(
                "A suspension reason is required.",
                nameof(reason));

        reason = reason.Trim();

        if (reason.Length > 300)
            throw new ArgumentException(
                "Suspension reason cannot exceed 300 characters.",
                nameof(reason));

        IsSuspended = true;
        SuspensionReason = reason;
        SuspendedAt = DateTime.UtcNow;
        SuspendedByUserId = administrator.UserId;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Reactivates a suspended account.
    /// Authorization must be enforced by the Application layer.
    /// </summary>
    public void Reactivate()
    {
        if (!IsSuspended)
            throw new InvalidOperationException(
                "This account is not suspended.");

        IsSuspended = false;
        SuspensionReason = null;
        SuspendedAt = null;
        SuspendedByUserId = null;
        UpdatedAt = DateTime.UtcNow;
    }

    private static string NormalizeRequired(
        string value,
        int maxLength,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                $"{parameterName} is required.",
                parameterName);

        value = value.Trim();

        if (value.Length > maxLength)
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);

        return value;
    }

    private static string NormalizeEmail(string email)
    {
        email = NormalizeRequired(email, 254, nameof(email));

        try
        {
            var address = new MailAddress(email);

            if (!string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Email address is invalid.",
                    nameof(email));
            }
        }
        catch (FormatException)
        {
            throw new ArgumentException(
                "Email address is invalid.",
                nameof(email));
        }

        return email.ToLowerInvariant();
    }

    private static string NormalizePhoneNumber(string phoneNumber)
    {
        phoneNumber = NormalizeRequired(
            phoneNumber, 30, nameof(phoneNumber));

        var normalized = new string(
            phoneNumber.Where(char.IsDigit).ToArray());

        if (normalized.Length < 7 || normalized.Length > 15)
            throw new ArgumentException(
                "Phone number must contain between 7 and 15 digits.",
                nameof(phoneNumber));

        return normalized;
    }
}
