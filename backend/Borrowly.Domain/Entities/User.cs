using System.Net.Mail;
using Borrowly.Domain.Common;
using Borrowly.Domain.Enums;

namespace Borrowly.Domain.Entities;

/// <summary>
/// Represents a Borrowly platform user.
/// Encapsulates account data, security state, verification, lockout, and suspension business rules.
/// </summary>
public class User : IAuditableEntity
{
    public int UserId { get; private set; }

    public string FullName { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public string? PhoneNumber { get; private set; }

    public AuthProvider AuthProvider { get; private set; }

    public string? ExternalProviderId { get; private set; }

    public bool HasPassword =>
        !string.IsNullOrEmpty(PasswordHash) &&
        !PasswordHash.StartsWith("EXTERNAL_ONLY:", StringComparison.Ordinal);

    public UserRole Role { get; private set; }

    public bool IsEmailVerified { get; private set; }

    public DateTime? EmailVerifiedAt { get; private set; }

    public string SecurityStamp { get; private set; } = null!;

    public int FailedLoginAttempts { get; private set; }

    public DateTime? LockoutEnd { get; private set; }

    public bool IsSuspended { get; private set; }

    public string? SuspensionReason { get; private set; }

    public DateTime? SuspendedAt { get; private set; }

    public int? SuspendedByUserId { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    public int? DeletedByUserId { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public User? SuspendedBy { get; private set; }

    public User? DeletedBy { get; private set; }

    public ICollection<Equipment> Equipments { get; private set; }
        = new List<Equipment>();

    public ICollection<RefreshToken> RefreshTokens { get; private set; }
        = new List<RefreshToken>();

    public ICollection<EmailVerificationCode> VerificationCodes { get; private set; }
        = new List<EmailVerificationCode>();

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
        AuthProvider = AuthProvider.Local;
        IsEmailVerified = false;
        SecurityStamp = GenerateSecurityStamp();
        FailedLoginAttempts = 0;
        IsSuspended = false;
        IsDeleted = false;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Creates a new verified Student account backed by an external OAuth/OIDC provider (e.g., Google).
    /// </summary>
    public static User CreateExternalUser(
        string fullName,
        string email,
        AuthProvider provider,
        string externalProviderId,
        DateTime utcNow)
    {
        if (provider == AuthProvider.Local)
            throw new ArgumentException("External provider must not be Local.", nameof(provider));

        if (string.IsNullOrWhiteSpace(externalProviderId))
            throw new ArgumentException("External provider ID is required.", nameof(externalProviderId));

        var user = new User
        {
            FullName = NormalizeRequired(fullName, 100, nameof(fullName)),
            Email = NormalizeEmail(email),
            PasswordHash = $"EXTERNAL_ONLY:{Guid.NewGuid():N}",
            PhoneNumber = null,
            Role = UserRole.Student,
            AuthProvider = provider,
            ExternalProviderId = NormalizeRequired(externalProviderId, 200, nameof(externalProviderId)),
            IsEmailVerified = true,
            EmailVerifiedAt = utcNow,
            SecurityStamp = GenerateSecurityStamp(),
            FailedLoginAttempts = 0,
            IsSuspended = false,
            IsDeleted = false,
            CreatedAt = utcNow
        };

        return user;
    }

    /// <summary>
    /// Links an external identity provider to an existing verified or unverified account.
    /// </summary>
    public void LinkExternalProvider(AuthProvider provider, string externalProviderId, DateTime utcNow)
    {
        EnsureNotDeleted();

        if (provider == AuthProvider.Local)
            throw new ArgumentException("External provider must not be Local.", nameof(provider));

        var normalizedExternalId = NormalizeRequired(externalProviderId, 200, nameof(externalProviderId));

        if (AuthProvider != AuthProvider.Local &&
            AuthProvider == provider &&
            string.Equals(ExternalProviderId, normalizedExternalId, StringComparison.Ordinal))
        {
            return;
        }

        AuthProvider = provider;
        ExternalProviderId = normalizedExternalId;

        if (!IsEmailVerified)
        {
            IsEmailVerified = true;
            EmailVerifiedAt = utcNow;
        }

        UpdatedAt = utcNow;
    }

    /// <summary>
    /// Updates the user's mutable profile information.
    /// </summary>
    public void UpdateProfile(string fullName, string? phoneNumber, DateTime utcNow)
    {
        EnsureNotDeleted();

        FullName = NormalizeRequired(fullName, 100, nameof(fullName));

        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            if (AuthProvider == AuthProvider.Local && !string.IsNullOrWhiteSpace(PhoneNumber))
            {
                throw new ArgumentException("Phone number is required.", nameof(phoneNumber));
            }
        }
        else
        {
            PhoneNumber = NormalizePhoneNumber(phoneNumber);
        }

        UpdatedAt = utcNow;
    }

    /// <summary>
    /// Replaces the password hash and rotates the security stamp to invalidate active sessions.
    /// </summary>
    public void ChangePassword(string newPasswordHash, DateTime utcNow)
    {
        EnsureNotDeleted();

        PasswordHash = NormalizeRequired(newPasswordHash, 255, nameof(newPasswordHash));
        RotateSecurityStamp(utcNow);
    }

    /// <summary>
    /// Marks the user's email address as verified.
    /// </summary>
    public void MarkEmailVerified(DateTime utcNow)
    {
        EnsureNotDeleted();

        if (IsEmailVerified)
            return;

        IsEmailVerified = true;
        EmailVerifiedAt = utcNow;
        UpdatedAt = utcNow;
    }

    /// <summary>
    /// Updates the user's role when performed by an administrator.
    /// </summary>
    public void UpdateRole(UserRole newRole, User administrator, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(administrator);
        EnsureNotDeleted();

        if (administrator.Role != UserRole.Admin)
            throw new InvalidOperationException(
                "Only administrators can change user roles.");

        if (!Enum.IsDefined(newRole))
            throw new ArgumentOutOfRangeException(nameof(newRole));

        if (administrator.UserId == UserId && UserId != 0 && newRole != Role)
            throw new InvalidOperationException(
                "An administrator cannot change their own role.");

        if (Role == newRole)
            return;

        Role = newRole;
        RotateSecurityStamp(utcNow);
    }

    /// <summary>
    /// Records a failed login attempt and locks the account when the threshold is reached.
    /// </summary>
    public void RecordFailedLogin(int maxAttempts, TimeSpan lockoutDuration, DateTime utcNow)
    {
        if (maxAttempts <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxAttempts));

        FailedLoginAttempts++;

        if (FailedLoginAttempts >= maxAttempts)
        {
            LockoutEnd = utcNow.Add(lockoutDuration);
        }

        UpdatedAt = utcNow;
    }

    /// <summary>
    /// Clears failed login tracking after a successful authentication.
    /// </summary>
    public void ResetLoginFailures(DateTime utcNow)
    {
        if (FailedLoginAttempts == 0 && LockoutEnd is null)
            return;

        FailedLoginAttempts = 0;
        LockoutEnd = null;
        UpdatedAt = utcNow;
    }

    public bool IsLockedOut(DateTime utcNow) =>
        LockoutEnd.HasValue && LockoutEnd.Value > utcNow;

    public void RotateSecurityStamp(DateTime utcNow)
    {
        SecurityStamp = GenerateSecurityStamp();
        UpdatedAt = utcNow;
    }

    /// <summary>
    /// Suspends this account when the acting user is an administrator.
    /// </summary>
    public void Suspend(User administrator, string reason)
    {
        ArgumentNullException.ThrowIfNull(administrator);
        EnsureNotDeleted();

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

        var now = DateTime.UtcNow;
        IsSuspended = true;
        SuspensionReason = reason;
        SuspendedAt = now;
        SuspendedByUserId = administrator.UserId;
        RotateSecurityStamp(now);
    }

    /// <summary>
    /// Reactivates a suspended account.
    /// Authorization must be enforced by the Application layer.
    /// </summary>
    public void Reactivate()
    {
        EnsureNotDeleted();

        if (!IsSuspended)
            throw new InvalidOperationException(
                "This account is not suspended.");

        IsSuspended = false;
        SuspensionReason = null;
        SuspendedAt = null;
        SuspendedByUserId = null;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Soft-deletes a user account while preserving historical equipment and borrowing audit records.
    /// </summary>
    public void SoftDelete(User administrator, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(administrator);

        if (administrator.Role != UserRole.Admin)
            throw new InvalidOperationException(
                "Only administrators can remove users.");

        if (IsDeleted)
            throw new InvalidOperationException(
                "This user has already been removed.");

        if (administrator.UserId == UserId && UserId != 0)
            throw new InvalidOperationException(
                "An administrator cannot remove their own account.");

        if (Role == UserRole.Admin)
            throw new InvalidOperationException(
                "Administrator accounts cannot be removed directly. Demote the account first.");

        IsDeleted = true;
        DeletedAt = utcNow;
        DeletedByUserId = administrator.UserId;
        RotateSecurityStamp(utcNow);
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
            throw new InvalidOperationException(
                "Removed accounts cannot be modified.");
    }

    private static string GenerateSecurityStamp() =>
        Guid.NewGuid().ToString("N");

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
