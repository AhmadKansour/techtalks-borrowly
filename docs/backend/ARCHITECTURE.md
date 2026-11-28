# Borrowly Backend Architecture

**Project:** `Borrowly.sln` / `Borrowly.slnx` (.NET 10)  
**Projects:** `Borrowly.Domain`, `Borrowly.Application`, `Borrowly.Infrastructure`, `Borrowly.Api`

---

## 1. Layer Breakdown & SOLID Boundaries

### `Borrowly.Domain` (Zero External NuGet Dependencies)

- **Entities:** `User`, `Category`, `Equipment`, `EquipmentImage`, `BorrowingRequest`, `HandoverRecord`, `ReturnRecord`, `RefreshToken`, `EmailVerificationCode`.
- **Design Rationale:** All properties expose `private set;` and mutate exclusively through domain methods (`UpdateProfile`, `ChangePassword`, `Suspend`, `Reactivate`, `SoftDelete`, `UpdateRole`, `RecordFailedLogin`, `Revoke`). This guarantees domain invariants cannot be bypassed by controllers or scripts.

### `Borrowly.Application`

- **Services:** `AuthService`, `EmailVerificationService`, `PasswordResetService`, `ProfileService`, `AdminUserService`.
- **Contracts:** Repository interfaces (`IUserRepository`, `IRefreshTokenRepository`, `IEmailVerificationCodeRepository`), `IUnitOfWork` (with `ExecuteInTransactionAsync`), `IJwtTokenService`, `IPasswordHasherService`, `IEmailSender`, `IGoogleTokenValidator`, `IDateTimeProvider`, `ICurrentUserService`.
- **Validation & Exceptions:** `InputValidationHelper` + typed `ApplicationExceptionBase` hierarchy (`DomainValidationException`, `AuthenticationFailedException`, `ForbiddenAccessException`, `ResourceNotFoundException`, `ConflictException`, `TooManyRequestsException`).

### `Borrowly.Infrastructure`

- **Persistence:** `BorrowlyDbContext` (`IEntityTypeConfiguration<T>` auto-discovered), `UnitOfWork`, repositories, and `DatabaseSeeder`.
- **Security & Integrations:**
  - `PasswordHasherService` (`Microsoft.AspNetCore.Identity.PasswordHasher<User>` PBKDF2).
  - `JwtTokenService` (HS256 JWTs, 64-byte CSPRNG refresh tokens, SHA-256 token hashing, HMAC-SHA256 6-digit OTP hashing).
  - `GoogleTokenValidator` (`Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync`).
  - `SmtpEmailSender` (STARTTLS Google SMTP on port `587`, HTML-encoded templates via `WebUtility.HtmlEncode`).

### `Borrowly.Api`

- **HTTP Middleware Pipeline (Execution Order):**
  1. `SecurityHeadersMiddleware` — Injects `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`, and `Cache-Control: no-store` on `/api/auth` & `/api/profile`.
  2. `ExceptionHandlingMiddleware` — Maps typed exceptions to uniform JSON `{ statusCode, code, message, traceId }` without leaking internal stack traces or connection strings.
  3. `UseHttpsRedirection` (Production/Staging only; skipped in Development so Vite `/api` proxy works over HTTP).
  4. `UseCors("FrontendCors")` — Whitelists configured frontend origins (`http://localhost:5173` by default).
  5. `UseRateLimiter()` — Enforces `AuthSensitivePolicy` sliding-window IP rate limiting (`RateLimiting:AuthPermitLimitPerMinute`, default `15` req/min).
  6. `UseAuthentication()` — Validates JWT Bearer signature/issuer/audience/lifetime + `OnTokenValidated` DB check for `SecurityStamp`, `!IsSuspended`, and `IsEmailVerified`.
  7. `UseAuthorization()` — Enforces `[Authorize]` and `[Authorize(Roles = "Admin")]`.
  8. `MapControllers()` — JSON enum string serialization (`JsonStringEnumConverter`).

---

## 2. Configuration & `.env` Loading (`DotEnvLoader`)

ASP.NET Core does not read `.env` files by default. [DotEnvLoader.cs](../../backend/Borrowly.Api/Configuration/DotEnvLoader.cs) walks up to 6 parent directories from `ContentRootPath`, loads `.env` values without overwriting existing OS environment variables, and maps friendly env names (`JWT_SECRET_KEY`, `GOOGLE_CLIENT_ID`, `SMTP_PASSWORD`, `CONNECTION_STRING`, etc.) directly into `IConfiguration`.

---

## 3. Startup Seeding (`DatabaseSeeder`)

When the API boots against a relational SQL Server instance (`!EF.IsDesignTime`), [DatabaseSeeder.cs](../../backend/Borrowly.Infrastructure/Persistence/DatabaseSeeder.cs) applies any pending migrations and idempotently seeds two verified accounts (`admin@gmail.com` / `Admin@12345` and `student@gmail.com` / `Student@12345`) for local testing.


## 4. Equipment Listings

The [Equipment Listings module](EQUIPMENT_LISTINGS.md) adds Student-only equipment and category controllers, application services, and EF Core repositories. Relational startup migration also seeds the category catalog through EF Core callbacks. The category callbacks run independently of the development test-account settings. See [Category Seeding](../database/CATEGORY_SEEDING.md).
