# Borrowly Authentication & User Management Architecture

## 1. Overview

Borrowly implements a **Clean Architecture** authentication, authorization, email verification, profile management, and admin governance system using **JWT Bearer Access Tokens** paired with **revocable, rotating Refresh Tokens** persisted in SQL Server.

### Core Capabilities

- **Public Student Registration** (`POST /api/auth/register`) — Always assigns `Student` role, checks email/phone uniqueness, hashes passwords with PBKDF2, and atomically issues a 6-digit email verification code via Google SMTP.
- **Email Verification** (`POST /api/auth/verify-email`, `POST /api/auth/resend-verification`) — Time-limited 6-digit codes stored as HMAC-SHA256 hashes with attempt limits and resend cooldown enforcement.
- **JWT Login & Refresh Rotation** (`POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`) — Short-lived HMAC-SHA256 JWT access tokens plus rotating SHA-256-hashed refresh tokens with reuse detection.
- **Self-Service Profile** (`GET /api/profile`, `PUT /api/profile`, `PUT /api/profile/password`) — Authenticated users can view/update their profile and change their password (revoking active sessions).
- **Admin Dashboard & Governance** (`GET/POST/PUT/DELETE /api/admin/...`) — Admin-only dashboard metrics, paged search/filtering, user creation, role assignment, suspension/blocking, reactivation, and soft deletion.

---

## 2. Clean Architecture & Design Principles

| Layer | Responsibility | Key Files |
|---|---|---|
| **Domain** (`Borrowly.Domain`) | Business invariants, entity state transitions, security rules | [User.cs](../../backend/Borrowly.Domain/Entities/User.cs), [RefreshToken.cs](../../backend/Borrowly.Domain/Entities/RefreshToken.cs), [EmailVerificationCode.cs](../../backend/Borrowly.Domain/Entities/EmailVerificationCode.cs) |
| **Application** (`Borrowly.Application`) | Use-case orchestration, DTOs, validation, repository/platform interfaces | [AuthService.cs](../../backend/Borrowly.Application/Services/AuthService.cs), [EmailVerificationService.cs](../../backend/Borrowly.Application/Services/EmailVerificationService.cs), [ProfileService.cs](../../backend/Borrowly.Application/Services/ProfileService.cs), [AdminUserService.cs](../../backend/Borrowly.Application/Services/AdminUserService.cs) |
| **Infrastructure** (`Borrowly.Infrastructure`) | EF Core persistence, PBKDF2 hashing, JWT generation, Google SMTP sender | [JwtTokenService.cs](../../backend/Borrowly.Infrastructure/Services/JwtTokenService.cs), [PasswordHasherService.cs](../../backend/Borrowly.Infrastructure/Services/PasswordHasherService.cs), [SmtpEmailSender.cs](../../backend/Borrowly.Infrastructure/Services/SmtpEmailSender.cs), [UserRepository.cs](../../backend/Borrowly.Infrastructure/Persistence/Repositories/UserRepository.cs) |
| **API** (`Borrowly.Api`) | HTTP endpoints, JWT Bearer validation + SecurityStamp checks, global exception handling, `.env` loader | [AuthController.cs](../../backend/Borrowly.Api/Controllers/AuthController.cs), [ProfileController.cs](../../backend/Borrowly.Api/Controllers/ProfileController.cs), [AdminUsersController.cs](../../backend/Borrowly.Api/Controllers/AdminUsersController.cs), [Program.cs](../../backend/Borrowly.Api/Program.cs) |

### Design Patterns Applied

- **Repository & Unit of Work (`IUserRepository`, `IRefreshTokenRepository`, `IEmailVerificationCodeRepository`, `IUnitOfWork`)** — Decouples Application services from EF Core and provides atomic transactions (`ExecuteInTransactionAsync`) so user creation and verification email delivery commit or roll back together.
- **Dependency Inversion (SOLID)** — Application depends solely on interfaces (`IJwtTokenService`, `IPasswordHasherService`, `IEmailSender`, `IDateTimeProvider`, `ICurrentUserService`).
- **Options Pattern (`JwtOptions`, `SmtpOptions`, `AuthSecurityOptions`)** — Strongly typed configuration populated from `appsettings.json` and `.env`.
- **Middleware Exception Mapping (`ExceptionHandlingMiddleware`)** — Maps typed application exceptions to consistent JSON error payloads without leaking stack traces.

---

## 3. Security Controls

1. **Password Storage:** Uses `Microsoft.AspNetCore.Identity.PasswordHasher<User>` (PBKDF2 with random per-user salt). Passwords require 8–128 characters with at least 1 uppercase letter, 1 lowercase letter, and 1 digit.
2. **JWT Access Tokens + SecurityStamp Validation:**
   - Signed with HMAC-SHA256 (`JWT_SECRET_KEY`, minimum 32 bytes).
   - Default lifetime: 15 minutes (`JWT_ACCESS_TOKEN_EXPIRATION_MINUTES`).
   - `JwtBearerEvents.OnTokenValidated` verifies the token's `security_stamp` claim against SQL Server on every authenticated request, immediately invalidating active access tokens upon password change, role update, suspension, or soft deletion.
3. **Refresh Token Rotation & Reuse Detection:**
   - Cryptographically random 64-byte tokens; only the SHA-256 hex digest is stored in `REFRESH_TOKEN`.
   - Every `/api/auth/refresh` call revokes the presented token and issues a fresh pair.
   - Replaying an already-revoked refresh token triggers reuse detection: all active refresh tokens for that user are revoked and `SecurityStamp` is rotated.
4. **Account Lockout & Anti-Enumeration:**
   - Login failures increment `FailedLoginAttempts` and lock the account for `AUTH_LOCKOUT_MINUTES` (default 15) after `AUTH_MAX_FAILED_LOGIN_ATTEMPTS` (default 5) failed attempts.
   - Non-existent accounts, deleted accounts, and wrong passwords all return generic `"Invalid email or password."` (`401`).
   - Account status checks (`IsSuspended`, `IsEmailVerified`) run only after password verification succeeds.
5. **Email Verification Code Hardening:**
   - Generated using `RandomNumberGenerator.GetInt32(0, 1_000_000)`.
   - Stored as `HMACSHA256(pepper, "{userId}:{code}")` and compared using `CryptographicOperations.FixedTimeEquals`.
   - Protected by expiry (`AUTH_VERIFICATION_CODE_EXPIRY_MINUTES`, default 10), max verification attempts (`AUTH_VERIFICATION_MAX_ATTEMPTS`, default 5), and resend cooldown (`AUTH_VERIFICATION_RESEND_COOLDOWN_SECONDS`, default 60).
6. **Admin Safety Invariants:**
   - Public `/api/auth/register` never accepts a role and always creates `Student`.
   - Admins cannot self-demote, self-suspend, or self-delete.
   - The last active Admin cannot be demoted, suspended, or deleted directly.

---

## 4. Environment Variables & Google SMTP Setup

Copy `.env.example` to `.env` at the repository root. [DotEnvLoader.cs](../../backend/Borrowly.Api/Configuration/DotEnvLoader.cs) loads `.env` automatically during API startup (without overwriting OS environment variables).

| Variable | Purpose | Default / Example |
|---|---|---|
| `CONNECTION_STRING` | SQL Server connection string | `Server=.\SQLEXPRESS;Database=BorrowlyDb;...` |
| `JWT_ISSUER` | JWT `iss` claim | `Borrowly.Api` |
| `JWT_AUDIENCE` | JWT `aud` claim | `Borrowly.Client` |
| `JWT_SECRET_KEY` | Symmetric HS256 signing key (min 32 chars) | Random 32+ char secret |
| `JWT_ACCESS_TOKEN_EXPIRATION_MINUTES` | Access token TTL in minutes | `15` |
| `JWT_VERIFICATION_CODE_PEPPER` | Optional HMAC key for verification codes | Random secret |
| `SMTP_HOST` | Google SMTP server | `smtp.gmail.com` |
| `SMTP_PORT` | STARTTLS SMTP port | `587` |
| `SMTP_ENABLE_SSL` | Enables TLS/SSL | `true` |
| `SMTP_USERNAME` | Gmail address used to authenticate | `your-app@gmail.com` |
| `SMTP_PASSWORD` | 16-character Google App Password | App Password (with 2FA enabled) |
| `SMTP_FROM_EMAIL` | Sender email header | `your-app@gmail.com` |
| `SMTP_FROM_NAME` | Sender display name | `Borrowly` |
| `AUTH_REFRESH_TOKEN_EXPIRY_DAYS` | Refresh token lifetime | `7` |
| `AUTH_VERIFICATION_CODE_EXPIRY_MINUTES` | OTP code expiry | `10` |
| `AUTH_VERIFICATION_MAX_ATTEMPTS` | Wrong OTP attempts before invalidation | `5` |
| `AUTH_VERIFICATION_RESEND_COOLDOWN_SECONDS` | Minimum wait between OTP resends | `60` |
| `AUTH_MAX_FAILED_LOGIN_ATTEMPTS` | Failed logins before lockout | `5` |
| `AUTH_LOCKOUT_MINUTES` | Lockout duration | `15` |

### Setting Up a Google App Password

1. Enable **2-Step Verification** on the Google account you want to send emails from.
2. Open **Google Account -> Security -> App passwords**.
3. Create an App Password (e.g., `Borrowly SMTP`) and place the generated 16-character password in `SMTP_PASSWORD`.

---

## 5. REST API Reference

### Authentication (`/api/auth`)

| Method | Route | Auth | Description |
|---|---|---|---|
| `POST` | `/api/auth/register` | Anonymous | Register a new `Student` account and send 6-digit email verification code (`201 Created`) |
| `POST` | `/api/auth/verify-email` | Anonymous | Verify email using `{ email, code }` (`200 OK`) |
| `POST` | `/api/auth/resend-verification` | Anonymous | Resend 6-digit verification code (`200 OK`, subject to cooldown `429`) |
| `POST` | `/api/auth/login` | Anonymous | Authenticate with `{ email, password }` and return `{ accessToken, refreshToken, user }` |
| `POST` | `/api/auth/refresh` | Anonymous | Exchange `{ refreshToken }` for a rotated `{ accessToken, refreshToken }` pair |
| `POST` | `/api/auth/logout` | Optional | Revoke supplied `refreshToken` (or all active user tokens when authenticated) |

### Profile (`/api/profile`)

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/profile` | Bearer | Get authenticated user's profile |
| `PUT` | `/api/profile` | Bearer | Update `{ fullName, phoneNumber }` |
| `PUT` | `/api/profile/password` | Bearer | Verify `currentPassword`, set `newPassword`, and revoke active refresh tokens |

### Admin User Management (`/api/admin`) — Requires `Role = Admin`

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/admin/dashboard` | Summary metrics (`totalUsers`, `activeUsers`, `suspendedUsers`, `adminCount`, `studentCount`, `unverifiedUsers`) |
| `GET` | `/api/admin/users?search=&role=&status=&page=1&pageSize=10` | Paged user directory with search, role, and status filtering |
| `GET` | `/api/admin/users/{id}` | Detailed user inspection including lockout and suspension metadata |
| `POST` | `/api/admin/users` | Create a user directly with chosen role (`Student` or `Admin`) |
| `PUT` | `/api/admin/users/{id}/role` | Promote or demote user role (`{ role }`) |
| `POST` | `/api/admin/users/{id}/suspend` | Block user with `{ reason }` and revoke active tokens |
| `POST` | `/api/admin/users/{id}/reactivate` | Unblock suspended user and clear failed login lockout |
| `DELETE` | `/api/admin/users/{id}` | Soft-delete user account and revoke active tokens |

---

## 6. Database Schema Additions

Applied via EF Core migration `20261124182750_AddAuthenticationAndEmailVerification`:

- **`USER` columns added:** `IsEmailVerified`, `EmailVerifiedAt`, `SecurityStamp`, `FailedLoginAttempts`, `LockoutEnd`, `IsDeleted`, `DeletedAt`, `DeletedByUserId`.
- **`REFRESH_TOKEN` table:** Stores `TokenHash` (unique index), `ExpiresAt`, `CreatedByIp`, `RevokedAt`, `RevokedReason`, `ReplacedByTokenHash`.
- **`EMAIL_VERIFICATION_CODE` table:** Stores `CodeHash`, `Purpose`, `ExpiresAt`, `AttemptCount`, `MaxAttempts`, `IsUsed`, `UsedAt`.

---

## 7. Frontend Routes

- `/login` — Existing Borrowly login screen integrated with `/api/auth/login`
- `/register` — Student registration integrated with `/api/auth/register`
- `/verify-email` — 6-digit email verification + resend workflow
- `/profile` — Authenticated profile editor & password update page
- `/admin` — Admin dashboard for user analytics, creation, role management, blocking/unblocking, and removal
