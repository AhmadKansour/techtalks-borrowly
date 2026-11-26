using System.Net;
using System.Net.Http.Json;
using Borrowly.Api.IntegrationTests.Fixtures;
using Borrowly.Application.DTOs.Auth;
using Microsoft.EntityFrameworkCore;

namespace Borrowly.Api.IntegrationTests.Functional;

[CollectionDefinition(nameof(ApiIntegrationCollection))]
public sealed class ApiIntegrationCollection : ICollectionFixture<BorrowlyWebApplicationFactory>;

[Collection(nameof(ApiIntegrationCollection))]
public sealed class RegistrationIntegrationTests
{
    private readonly BorrowlyWebApplicationFactory _factory;

    public RegistrationIntegrationTests(BorrowlyWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static string UniquePhone() =>
        $"96170{Random.Shared.Next(100_000, 999_999)}";

    [Fact]
    public async Task A01_Register_WithValidData_CreatesUnverifiedStudentAndSendsCode()
    {
        var client = _factory.CreateClient();
        var email = $"reg-{Guid.NewGuid():N}@university.edu";
        var phone = UniquePhone();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Alice Student",
            email,
            phoneNumber = phone,
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(body);
        Assert.True(body.RequiresEmailVerification);
        Assert.Equal(email, body.Email);

        await using var db = _factory.CreateDbContext();
        var saved = await db.Users.SingleAsync(u => u.Email == email);
        Assert.Equal("Student", saved.Role.ToString());
        Assert.False(saved.IsEmailVerified);
        Assert.NotNull(_factory.EmailSender.GetLatestCode(email, "EmailVerification"));
    }

    [Theory]
    [InlineData("", "a@b.edu", "96170123456", "SecureUser!99", "SecureUser!99")]
    [InlineData("Valid Name", "", "96170123456", "SecureUser!99", "SecureUser!99")]
    [InlineData("Valid Name", "a@b.edu", "", "SecureUser!99", "SecureUser!99")]
    [InlineData("Valid Name", "a@b.edu", "96170123456", "", "")]
    public async Task A02_Register_MissingRequiredFields_ReturnsBadRequest(
        string fullName, string email, string phone, string password, string confirmPassword)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName, email, phoneNumber = phone, password, confirmPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("student@")]
    [InlineData("@university.edu")]
    [InlineData("student@.com")]
    public async Task A03_Register_InvalidEmailFormat_ReturnsBadRequest(string invalidEmail)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Test Student",
            email = invalidEmail,
            phoneNumber = UniquePhone(),
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A04_Register_NormalizesEmailAndWhitespace()
    {
        var client = _factory.CreateClient();
        var raw = $"  Mixed.Case.{Guid.NewGuid():N}@UNIVERSITY.EDU  ";
        var expected = raw.Trim().ToLowerInvariant();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "  Trimmed Student  ",
            email = raw,
            phoneNumber = UniquePhone(),
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.Equal(expected, body!.Email);
        Assert.Equal("Trimmed Student", body.FullName);
    }

    [Fact]
    public async Task A05_Register_DuplicateEmail_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var email = $"dup-{Guid.NewGuid():N}@university.edu";

        var first = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "First Person",
            email,
            phoneNumber = UniquePhone(),
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Second Person",
            email = email.ToUpperInvariant(),
            phoneNumber = UniquePhone(),
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(second);
        Assert.Equal("EMAIL_ALREADY_EXISTS", code);
    }

    [Fact]
    public async Task A06_Register_DuplicatePhoneNumber_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var phone = UniquePhone();

        var first = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "First Phone",
            email = $"p1-{Guid.NewGuid():N}@university.edu",
            phoneNumber = phone,
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Second Phone",
            email = $"p2-{Guid.NewGuid():N}@university.edu",
            phoneNumber = $"+{phone}",
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(second);
        Assert.Equal("PHONE_ALREADY_EXISTS", code);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("abcdefg")]
    [InlineData("12345678901234567890")]
    public async Task A07_Register_InvalidPhoneNumber_ReturnsBadRequest(string badPhone)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Bad Phone",
            email = $"badp-{Guid.NewGuid():N}@university.edu",
            phoneNumber = badPhone,
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Short1")]
    [InlineData("alllowercase123")]
    [InlineData("ALLUPPERCASE123")]
    [InlineData("NoDigitsHere")]
    [InlineData("Password123")]
    public async Task A08_Register_WeakOrBreachedPassword_ReturnsBadRequest(string weakPassword)
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Weak Pass",
            email = $"weak-{Guid.NewGuid():N}@university.edu",
            phoneNumber = UniquePhone(),
            password = weakPassword,
            confirmPassword = weakPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A09_Register_PasswordMismatch_ReturnsBadRequest()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Mismatch Student",
            email = $"mis-{Guid.NewGuid():N}@university.edu",
            phoneNumber = UniquePhone(),
            password = "SecureUser!99",
            confirmPassword = "DifferentUser!99"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (_, code, _) = await BorrowlyWebApplicationFactory.ReadErrorAsync(response);
        Assert.Equal("PASSWORD_MISMATCH", code);
    }

    [Fact]
    public async Task A10_A11_Register_IgnoresRoleInjectionAndAssignsStudent()
    {
        var client = _factory.CreateClient();
        var email = $"roleinj-{Guid.NewGuid():N}@university.edu";

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Role Injector",
            email,
            phoneNumber = UniquePhone(),
            password = "SecureUser!99",
            confirmPassword = "SecureUser!99",
            role = "Admin",
            isEmailVerified = true
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await using var db = _factory.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Email == email);
        Assert.Equal("Student", user.Role.ToString());
        Assert.False(user.IsEmailVerified);
    }

    [Fact]
    public async Task A12_Register_WhenSmtpFails_RollsBackUserCreationAtomically()
    {
        var client = _factory.CreateClient();
        var email = $"rollback-{Guid.NewGuid():N}@university.edu";

        _factory.EmailSender.ThrowOnSend = true;
        try
        {
            var response = await client.PostAsJsonAsync("/api/auth/register", new
            {
                fullName = "Rollback Test",
                email,
                phoneNumber = UniquePhone(),
                password = "SecureUser!99",
                confirmPassword = "SecureUser!99"
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            await using var db = _factory.CreateDbContext();
            var exists = await db.Users.AnyAsync(u => u.Email == email);
            Assert.False(exists);
        }
        finally
        {
            _factory.EmailSender.ThrowOnSend = false;
        }
    }
}
