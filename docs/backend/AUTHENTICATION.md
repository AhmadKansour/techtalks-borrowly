# Borrowly Authentication, OAuth & Security Architecture

## 1. Overview

Borrowly implements a **Clean Architecture** authentication, third-party identity, password recovery, session audit, profile management, and admin governance system using **JWT Bearer Access Tokens** paired with **revocable, rotating Refresh Tokens** persisted in SQL Server.

### Core Capabilities

- **Public Student Registration** (`POST /api/auth/register`) — Always assigns `Student` role, checks email/phone uniqueness, validates password complexity & breach resistance, blocks bot honeypot triggers, and atomically issues a 6-digit email verification code via Google SMTP.
- **Google OAuth 2.0 Sign-Up / Sign-In** (`POST /api/auth/google`, `GET /api/auth/providers`) — Validates Google Identity Services ID tokens cryptographically with `Google.Apis.Auth`, provisions verified `Student` accounts on first sign-in, or links existing email-matched accounts.
- **Email Verification** (`POST /api/auth/verify-email`, `POST /api/auth/resend-verification`) — Time-limited 6-digit codes stored as HMAC-SHA256 hashes with attempt limits and resend cooldown enforcement.
- **Forgot Password & 3-Step Recovery** (`POST /api/auth/forgot-password`, `POST /api/auth/verify-reset-code`, `POST /api/auth/reset-password`) — Sends a 6-digit recovery code to the user's email, verifies the code, resets and confirms the new password, clears lockouts, rotates `SecurityStamp`, and revokes all active refresh tokens.
- **JWT Login, Refresh Rotation & Global Sign-Out** (`POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `POST /api/auth/logout-all`) — Short-lived HMAC-SHA256 JWT access tokens plus rotating SHA-256-hashed refresh tokens with reuse detection.
- **Self-Service Profile & Active Sessions** (`GET/PUT /api/profile`, `PUT /api/profile/password`, `GET /api/profile/sessions`, `DELETE /api/profile/sessions/{id}`) — View/edit account info, change/set password, inspect signed-in devices (`UserAgent` + IP), and revoke individual sessions.
- **Admin Dashboard & Governance** (`GET/POST/PUT/DELETE /api/admin/...`) — Admin-only dashboard metrics, paged search/filtering, user creation, role assignment, suspension/blocking, reactivation, and soft deletion.

---

## 2. Clean Architecture & Design Principles

| Layer | Responsibility | Key Files |
|---|---|---|
| **Domain** (`Borrowly.Domain`) | Business invariants, entity state transitions, external user factory, security rules | [User.cs](../../backend/Borrowly.Domain/Entities/User.cs), [RefreshToken.cs](../../backend/Borrowly.Domain/Entities/RefreshToken.cs), [EmailVerificationCode.cs](../../backend/Borrowly.Domain/Entities/EmailVerificationCode.cs) |
| **Application** (`Borrowly.Application`) | Use-case orchestration, DTOs, password policy & personal-info checks, repository/platform interfaces | [AuthService.cs](../../backend/Borrowly.Application/Services/AuthService.cs), [EmailVerificationService.cs](../../backend/Borrowly.Application/Services/EmailVerificationService.cs), [PasswordResetService.cs](../../backend/Borrowly.Application/Services/PasswordResetService.cs), [ProfileService.cs](../../backend/Borrowly.Application/Services/ProfileService.cs), [AdminUserService.cs](../../backend/Borrowly.Application/Services/AdminUserService.cs) |
| **Infrastructure** (`Borrowly.Infrastructure`) | EF Core persistence, PBKDF2 hashing, JWT generation, Google ID token validation, Google SMTP sender, test user seeder | [JwtTokenService.cs](../../backend/Borrowly.Infrastructure/Services/JwtTokenService.cs), [GoogleTokenValidator.cs](../../backend/Borrowly.Infrastructure/Services/GoogleTokenValidator.cs), [PasswordHasherService.cs](../../backend/Borrowly.Infrastructure/Services/PasswordHasherService.cs), [SmtpEmailSender.cs](../../backend/Borrowly.Infrastructure/Services/SmtpEmailSender.cs), [DatabaseSeeder.cs](../../backend/Borrowly.Infrastructure/Persistence/DatabaseSeeder.cs) |
| **API** (`Borrowly.Api`) | HTTP endpoints, rate limiting, security headers, JWT `SecurityStamp` validation, global exception handling, `.env` loader | [AuthController.cs](../../backend/Borrowly.Api/Controllers/AuthController.cs), [ProfileController.cs](../../backend/Borrowly.Api/Controllers/ProfileController.cs), [AdminUsersController.cs](../../backend/Borrowly.Api/Controllers/AdminUsersController.cs), [SecurityHeadersMiddleware.cs](../../backend/Borrowly.Api/Middleware/SecurityHeadersMiddleware.cs), [Program.cs](../../backend/Borrowly.Api/Program.cs) |

---

## 3. Authentication & Registration Security Features

In addition to core JWT signing, PBKDF2 hashing, refresh token rotation, and account lockout, Borrowly enforces six dedicated hardening controls:

1. **HTTP Security Headers Middleware** ([SecurityHeadersMiddleware.cs](../../backend/Borrowly.Api/Middleware/SecurityHeadersMiddleware.cs))
   - Adds `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-Permitted-Cross-Domain-Policies: none`, and restrictive `Permissions-Policy`.
   - Enforces `Cache-Control: no-store, no-cache, must-revalidate` and `Pragma: no-cache` on all `/api/auth` and `/api/profile` responses.
2. **Per-IP Sliding-Window Rate Limiting** ([Program.cs](../../backend/Borrowly.Api/Program.cs))
   - Applies ASP.NET Core's sliding-window rate limiter (`AuthSensitivePolicy`, 15 requests/minute per IP across 4 segments) to `register`, `login`, `google`, `verify-email`, `resend-verification`, `forgot-password`, `verify-reset-code`, and `reset-password`, returning structured JSON `429 Too Many Requests`.
3. **Breached Password Blacklist & Personal-Info Similarity Guard** ([InputValidationHelper.cs](../../backend/Borrowly.Application/Common/Security/InputValidationHelper.cs))
   - Rejects common breached passwords (e.g., `Password123`, `Admin1234`, `Qwerty123`, `Borrowly123`).
   - Rejects passwords containing the user's email local-part or name tokens (4+ characters).
4. **Timing-Attack Mitigation on Login** ([AuthService.cs](../../backend/Borrowly.Application/Services/AuthService.cs))
   - Runs a constant-work PBKDF2 hash verification against a dummy hash when an email does not exist or belongs to a passwordless Google account, preventing response-timing email enumeration.
5. **Active Sessions Audit & Remote / Global Revocation** ([ProfileService.cs](../../backend/Borrowly.Application/Services/ProfileService.cs), [AuthService.cs](../../backend/Borrowly.Application/Services/AuthService.cs))
   - Records `CreatedByIp` and `UserAgent` on each `RefreshToken`.
   - Users can inspect active sessions in `/profile`, revoke specific devices (`DELETE /api/profile/sessions/{id}`), or revoke all devices globally (`POST /api/auth/logout-all`, which also rotates `SecurityStamp`).
6. **Registration Bot Honeypot & Live Password Strength Meter** ([Register.jsx](../../frontend/src/pages/Register.jsx), [PasswordStrengthMeter.jsx](../../frontend/src/components/PasswordStrengthMeter.jsx))
   - Invisible off-screen `website` honeypot field rejects automated bot submissions (`BOT_DETECTED`) while live UI feedback guides users toward strong passwords.

### Baseline Core Controls

- **JWT `SecurityStamp` Enforcement:** `JwtBearerEvents.OnTokenValidated` validates the token's `security_stamp` claim against SQL Server on every authenticated request, immediately invalidating access tokens after password changes, password resets, role changes, suspensions, or `logout-all`.
- **Refresh Token Reuse Detection:** Replaying a rotated/revoked refresh token immediately revokes all active refresh tokens for that user and rotates `SecurityStamp`.
- **Admin Safety Guards:** Public signup and Google Sign-In always assign `Student`. Admins cannot self-demote, self-suspend, self-delete, or demote the last active Admin.

---

## 4. Test Accounts (Seeded Automatically)

On startup against SQL Server, [DatabaseSeeder.cs](../../backend/Borrowly.Infrastructure/Persistence/DatabaseSeeder.cs) seeds two verified test users idempotently:

| Role | Email | Password | Intended Test Flow |
|---|---|---|---|
| **Admin** | `admin@gmail.com` | `Admin@12345` | Log in -> `/admin` Dashboard (create users, change roles, block/unblock, soft-delete) |
| **Student** | `student@gmail.com` | `Student@12345` | Log in -> `/profile` (edit profile, change password, manage active sessions) |

---

## 5. Environment Variables, Google SMTP & Google OAuth Setup

Copy `.env.example` to `.env` at the repository root. [DotEnvLoader.cs](../../backend/Borrowly.Api/Configuration/DotEnvLoader.cs) loads `.env` automatically at startup without overwriting OS environment variables.

| Variable | Purpose | Default / Example |
|---|---|---|
| `CONNECTION_STRING` | SQL Server connection string | `Server=.\SQLEXPRESS;Database=BorrowlyDb;...` |
| `JWT_ISSUER` / `JWT_AUDIENCE` | JWT issuer & audience claims | `Borrowly.Api` / `Borrowly.Client` |
| `JWT_SECRET_KEY` | Symmetric HS256 signing key (min 32 chars) | Random 32+ char secret |
| `JWT_ACCESS_TOKEN_EXPIRATION_MINUTES` | Access token TTL in minutes | `15` |
| `JWT_VERIFICATION_CODE_PEPPER` | Optional HMAC key for 6-digit OTPs | Random secret |
| `GOOGLE_CLIENT_ID` | Google Cloud OAuth 2.0 Web Client ID | `123456-abc.apps.googleusercontent.com` |
| `SMTP_HOST` / `SMTP_PORT` / `SMTP_ENABLE_SSL` | Google SMTP configuration | `smtp.gmail.com` / `587` / `true` |
| `SMTP_USERNAME` / `SMTP_PASSWORD` | Gmail address & 16-char Google App Password | App Password (2FA enabled) |
| `SMTP_FROM_EMAIL` / `SMTP_FROM_NAME` | Email sender header | `your-app@gmail.com` / `Borrowly` |
| `AUTH_REFRESH_TOKEN_EXPIRY_DAYS` | Refresh token lifetime | `7` |
| `AUTH_VERIFICATION_CODE_EXPIRY_MINUTES` | OTP code TTL (verification & password reset) | `10` |
| `AUTH_VERIFICATION_MAX_ATTEMPTS` | Max incorrect OTP attempts before lock | `5` |
| `AUTH_VERIFICATION_RESEND_COOLDOWN_SECONDS` | Cooldown between OTP emails | `60` |
| `AUTH_MAX_FAILED_LOGIN_ATTEMPTS` / `AUTH_LOCKOUT_MINUTES` | Account lockout threshold & duration | `5` / `15` |

### Setting Up Google OAuth Client ID

1. Open **Google Cloud Console -> APIs & Services -> Credentials**.
2. Create an **OAuth client ID** of type **Web application**.
3. Add `http://localhost:5173` to **Authorized JavaScript origins**.
4. Copy the generated Client ID into `GOOGLE_CLIENT_ID` in `.env`.

### Setting Up Google SMTP App Password

1. Enable **2-Step Verification** on the sender Google account.
2. Open **Google Account -> Security -> App passwords** and create a new 16-character App Password.
3. Set `SMTP_USERNAME`, `SMTP_PASSWORD`, and `SMTP_FROM_EMAIL` in `.env`.

---

## 6. REST API Reference

### Authentication (`/api/auth`)

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/auth/providers` | Anonymous | Returns `{ googleEnabled, googleClientId }` for frontend OAuth initialization |
| `POST` | `/api/auth/register` | Anonymous | Register `Student` account + send 6-digit email verification code (`201 Created`) |
| `POST` | `/api/auth/verify-email` | Anonymous | Verify email using `{ email, code }` |
| `POST` | `/api/auth/resend-verification` | Anonymous | Resend 6-digit verification code (cooldown-enforced) |
| `POST` | `/api/auth/login` | Anonymous | Authenticate with `{ email, password }` -> returns `{ accessToken, refreshToken, user }` |
| `POST` | `/api/auth/google` | Anonymous | Sign in or register via Google `{ idToken }` -> returns `{ accessToken, refreshToken, user }` |
| `POST` | `/api/auth/forgot-password` | Anonymous | Send 6-digit password reset code to `{ email }` via Google SMTP |
| `POST` | `/api/auth/verify-reset-code` | Anonymous | Check `{ email, code }` validity before showing new-password fields |
| `POST` | `/api/auth/reset-password` | Anonymous | Verify `{ email, code, newPassword, confirmPassword }`, update password, and revoke active sessions |
| `POST` | `/api/auth/refresh` | Anonymous | Rotate `{ refreshToken }` for a fresh token pair |
| `POST` | `/api/auth/logout` | Optional | Revoke supplied `refreshToken` |
| `POST` | `/api/auth/logout-all` | Bearer | Revoke all active refresh tokens and rotate `SecurityStamp` |

### Profile & Sessions (`/api/profile`)

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/profile` | Bearer | Get authenticated user's profile (`authProvider`, `hasPassword`, etc.) |
| `PUT` | `/api/profile` | Bearer | Update `{ fullName, phoneNumber }` (`phoneNumber` optional for Google accounts until set) |
| `PUT` | `/api/profile/password` | Bearer | Change local password (or set initial password for Google accounts) and revoke active tokens |
| `GET` | `/api/profile/sessions` | Bearer | List active refresh sessions (`CreatedByIp`, `UserAgent`, `IsCurrent`) |
| `DELETE` | `/api/profile/sessions/{sessionId}` | Bearer | Revoke a specific session |

### Admin User Management (`/api/admin`) — Requires `Role = Admin`

| Method | Route | Description |
|---|---|---|
| `GET` | `/api/admin/dashboard` | Summary metrics (`totalUsers`, `activeUsers`, `suspendedUsers`, `adminCount`, `studentCount`, `unverifiedUsers`) |
| `GET` | `/api/admin/users?search=&role=&status=&page=1&pageSize=10` | Paged user directory |
| `GET` | `/api/admin/users/{id}` | Detailed user inspection |
| `POST` | `/api/admin/users` | Create a user with chosen role (`Student` or `Admin`) |
| `PUT` | `/api/admin/users/{id}/role` | Promote or demote user role |
| `POST` | `/api/admin/users/{id}/suspend` | Block user with `{ reason }` and revoke active tokens |
| `POST` | `/api/admin/users/{id}/reactivate` | Unblock suspended user and clear lockout |
| `DELETE` | `/api/admin/users/{id}` | Soft-delete user and revoke active tokens |

---

## 7. Database Schema Migrations

1. `20261124182750_AddAuthenticationAndEmailVerification` — Security fields on `USER`, `REFRESH_TOKEN`, `EMAIL_VERIFICATION_CODE`.
2. `20261124203325_AddExternalAuthAndSessionMetadata` — `USER.AuthProvider`, `USER.ExternalProviderId`, filtered unique indexes for `PhoneNumber` (nullable for Google users) and `(AuthProvider, ExternalProviderId)`, plus `REFRESH_TOKEN.UserAgent`.

---

## 8. Frontend Routes

- `/login` — Email/password login, Forgot Password link, and Google Sign-In button
- `/register` — Student signup with live password strength meter, honeypot bot guard, and Google Sign-Up
- `/verify-email` — 6-digit email verification + resend workflow
- `/forgot-password` — 3-step password recovery (Request Code -> Verify Code -> Reset & Confirm Password)
- `/profile` — Profile editor, password management, and active device session revocation
- `/admin` — Admin dashboard for user analytics, creation, role management, blocking/unblocking, and soft deletion
