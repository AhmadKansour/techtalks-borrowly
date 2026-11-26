# Borrowly Authentication Testing, Bug Hunting & Security Audit Report

**Date:** 2026-11-25  
**Branch:** `feature/authentication_implementation`  
**Scope:** Backend (`Borrowly.Domain`, `Borrowly.Application`, `Borrowly.Infrastructure`, `Borrowly.Api`) + Frontend (`frontend/`) + SQL Server Express (`BorrowlyDb` / isolated test DBs)

---

## 1. Authentication Test Plan

### 1.1 Architecture Under Test

Borrowly uses **stateless JWT Bearer Access Tokens** (`Authorization: Bearer <token>`, HMAC-SHA256, 15-minute TTL) paired with **revocable, rotating Refresh Tokens** (64-byte random tokens stored as SHA-256 hashes in SQL Server `REFRESH_TOKEN`), plus:
- **SecurityStamp DB validation** in `JwtBearerEvents.OnTokenValidated` (immediately invalidates active JWTs on logout-all, suspension, role change, password change/reset, or soft deletion).
- **Email verification & 3-step password reset** via Google SMTP 6-digit OTPs stored as HMAC-SHA256 hashes in `EMAIL_VERIFICATION_CODE`.
- **Google OAuth 2.0 ID token sign-in** validated via `Google.Apis.Auth`.
- **Defensive HTTP controls**: `SecurityHeadersMiddleware`, per-IP sliding-window `RateLimiter`, CORS policy, timing-attack dummy PBKDF2 check, common/personal-info password rejection, and registration honeypot field.

### 1.2 Testing Strategy & Tools

| Layer | Project / Tool | Strategy |
|---|---|---|
| **Domain Unit Tests** | `tests/Borrowly.Domain.Tests` (xUnit) | Direct entity invariant, boundary, lockout, and state-transition verification |
| **Application Service Tests** | `tests/Borrowly.Application.Tests` (xUnit) | End-to-end orchestration with in-memory repositories, real `PasswordHasherService` & `JwtTokenService`, fake SMTP & Google validator |
| **Infrastructure & SQL Tests** | `tests/Borrowly.Infrastructure.Tests` (xUnit + SQL Server) | Real EF Core migrations, unique indexes, FK constraints, concurrency tokens |
| **Full HTTP API & Security Integration Tests** | `tests/Borrowly.Api.IntegrationTests` (`WebApplicationFactory<Program>` + real SQL Server Express) | Real ASP.NET Core HTTP pipeline: Routing, RateLimiter, SecurityHeaders, JwtBearer `OnTokenValidated`, ExceptionHandlingMiddleware, Controllers, EF Core + SQL Server |
| **Frontend Component & Flow Tests** | `frontend/src/__tests__/AuthFlows.test.jsx` (Vitest + React Testing Library + jsdom) | Form validation, login navigation, `EMAIL_NOT_VERIFIED` handling, `ProtectedRoute`, `AppNavbar` RBAC, logout cleanup, expired session redirect |

### 1.3 Justified Architectural Exclusions (Cookie & CSRF Items)

Because Borrowly implements **JWT Bearer tokens sent via `Authorization` header** (and sets **zero authentication cookies**), cookie-specific and CSRF-cookie-specific items from generic checklists are adapted or excluded as follows:
- **Excluded (N/A by architecture):** Cookie `HttpOnly` / `Secure` / `SameSite` flags, cookie ticket tampering, and server-side CSRF antiforgery tokens (no auth cookies exist; browsers never auto-attach `Authorization` headers on cross-site requests).
- **Tested instead (Category G & Security Category D):** `Set-Cookie` absence proof, JWT Bearer signature/issuer/audience/expiration/`SecurityStamp` validation, `SecurityHeadersMiddleware` (`X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Cache-Control: no-store`), and CORS origin enforcement.

---

## 2. Test Case Inventory

### 2.1 Functional & Technical Test Suites

| Category | Test Suite / File | Cases Covered | Status |
|---|---|---|---|
| **A. Registration (12+)** | `RegistrationIntegrationTests.cs` (`A01`–`A12`, parameterized theories) | Valid signup, missing fields, invalid emails, normalization, duplicate email/phone, invalid phone, weak/breached password, mismatch, role injection prevention, atomic SMTP rollback | **Passed** |
| **B. Login & Password (12+)** | `LoginAndPasswordIntegrationTests.cs` (`B01`–`B12`) + `AuthenticationFlowTests.cs` | Valid login, wrong password/unknown email generic parity, case/whitespace normalization, suspended rejection, lockout counter/window/expiry, password change & hash verification, forgot/verify/reset password | **Passed** |
| **C. Logout & Sessions (10)** | `SessionAndLogoutIntegrationTests.cs` (`C01`–`C10`) + `AuthenticationFlowTests.cs` | Logout revocation, reuse prevention, expired token rejection, session persistence, suspension revocation, `logout-all`, multi-device isolation, concurrent logout/profile | **Passed** |
| **D. Profile Management (10)** | `ProfileIntegrationTests.cs` (`D01`–`D10`) + `AdminAndProfileTests.cs` | Get profile, update name/phone, ignore protected fields (`email`, `role`, `userId`, `isEmailVerified`), invalid data, duplicate phone conflict, horizontal isolation | **Passed** |
| **E. Authorization & Roles (12)** | `AuthorizationAndAdminIntegrationTests.cs` (`E01`–`E12`) | Student permitted/forbidden routes, Admin access, anonymous `401`, Admin user creation, role promotion, `SecurityStamp` invalidation on role change, malformed role rejection | **Passed** |
| **F. Admin User Management (10)** | `AuthorizationAndAdminIntegrationTests.cs` (`F01`–`F10`) + `AdminAndProfileTests.cs` | Paged listing, role/status filtering, user creation, suspend/reactivate, double-suspend/double-reactivate guards, Admin-suspend policy, self-suspend block, audit metadata | **Passed** |
| **G. Auth Pipeline, Headers & CORS (10)** | `AuthPipelineAndHeadersIntegrationTests.cs` (`G01`–`G10`) | Security headers, `no-store` caching, missing/malformed/wrong-key/expired JWT rejection, stale `SecurityStamp` rejection, CORS allow/block | **Passed** |
| **H. Infrastructure & DB (10+)** | `DatabaseResilienceAndConcurrencyTests.cs` (`H01`–`H10`) + `Borrowly.Infrastructure.Tests` (13 tests) | Password hash/metadata/session persistence, revocation persistence, SQL unique email & phone constraints, concurrent registration race condition, EF migrations | **Passed** |
| **I. Frontend Auth (7 suites / 8 behaviors)** | `frontend/src/__tests__/AuthFlows.test.jsx` (`I01`–`I08`) | Registration & login validation, Admin login navigation, `EMAIL_NOT_VERIFIED` handling, `ProtectedRoute` auth/admin guards, `AppNavbar` RBAC + logout cleanup, expired session redirect | **Passed** |
| **J. Error Handling & Resilience (6)** | `DatabaseResilienceAndConcurrencyTests.cs` (`J01`–`J06`) | Malformed JSON safe `400`, repeated logout idempotency, invalid external token safe `401` without secret/stacktrace leakage | **Passed** |
| **Domain Security & Entities** | `Borrowly.Domain.Tests` (144 tests) | `User`, `RefreshToken`, `EmailVerificationCode`, `Equipment`, `BorrowingRequest`, `HandoverRecord`, `ReturnRecord` | **Passed** |

### 2.2 Dedicated Security Tests (30 Scenarios in `SecurityAuditTests.cs`)

| ID | Category | Threat / Attack Scenario | Expected Secure Behavior | Result |
|---|---|---|---|---|
| `SEC01` | Auth Attacks | Brute-force login flood from single IP | Sliding-window rate limiter returns `429 RATE_LIMITED` after 15 req/min | **Passed** |
| `SEC02` | Auth Attacks | Credential stuffing against target account | Account locks (`429 ACCOUNT_LOCKED`) after 5 failed attempts | **Passed** |
| `SEC03` | Auth Attacks | Account enumeration via forgot-password / resend / login | Generic identical responses for existing vs non-existing emails | **Passed** |
| `SEC04` | Auth Attacks | `alg=none` unsigned JWT & empty Bearer token | `401 Unauthorized` | **Passed** |
| `SEC05` | Auth Attacks | Brute-forcing 6-digit password reset OTP | Code invalidated after 5 wrong attempts (`RESET_ATTEMPTS_EXCEEDED`) | **Passed** |
| `SEC06` | Auth Attacks | Empty/whitespace malformed credentials | `400 Bad Request` | **Passed** |
| `SEC07` | AuthZ Attacks | Horizontal escalation: Student A revokes Student B's session ID | `404 NotFound`; victim session stays active | **Passed** |
| `SEC08` | AuthZ Attacks | Vertical escalation: Student calls Admin delete/suspend/reactivate | `403 Forbidden` | **Passed** |
| `SEC09–10` | AuthZ Attacks | Role injection (`"role": "Admin"`) in register/profile JSON | Ignored by DTO binding; role remains `Student` | **Passed** |
| `SEC11` | AuthZ Attacks | Admin route ID manipulation (`/api/admin/users/999999`) | `404 NotFound` | **Passed** |
| `SEC12` | AuthZ Attacks | Reusing stale Admin JWT after demotion to Student | Immediately rejected (`401`) via `SecurityStamp` check | **Passed** |
| `SEC13` | Session Attacks | Session fixation across logins | Every login mints distinct JWT `jti` and random refresh token | **Passed** |
| `SEC14–16` | Session Attacks | Refresh token reuse after rotation / logout / suspension | Rotated-token replay revokes all sessions (`TOKEN_REUSE_DETECTED`); logout/suspension rejected (`401`) | **Passed** |
| `SEC17` | Session Attacks | Tampered JWT payload with original signature | `401 Unauthorized` | **Passed** |
| `SEC18` | Session Attacks | Refresh token presented at exact 7-day expiry boundary | `401 Unauthorized` | **Passed** |
| `SEC19–22` | Browser/CSRF | Cross-origin login, ambient cookie check, security headers | Zero `Set-Cookie` headers; untrusted `Origin` blocked by CORS; `X-Frame-Options: DENY` | **Passed** |
| `SEC23` | Injection | SQL injection payloads (`' OR 1=1 --`, `DROP TABLE [USER]`) | EF Core parameterized queries neutralize injection safely | **Passed** |
| `SEC24` | Injection | XSS payload `<script>alert('xss')</script>` in `FullName` | Returned as `application/json` with `X-Content-Type-Options: nosniff`; HTML-encoded in emails | **Passed** |
| `SEC25–26` | Injection | Mass assignment (`isDeleted`, `isSuspended`, `securityStamp`) | Ignored by typed DTOs | **Passed** |
| `SEC27–30` | Disclosure | Secrets/hashes/stack traces in API responses | `passwordHash`, `securityStamp`, `tokenHash`, connection strings never exposed | **Passed** |

---

## 3. Broader Security Threat Review (20 General Scenarios)

| # | Threat Area | Assessment & Action Taken |
|---|---|---|
| 1 | **JWT revocation gap before 15m expiry** | **Code Fix + Automated Test:** `OnTokenValidated` validates `security_stamp` against SQL Server on every request (`G09`, `SEC12`). |
| 2 | **Refresh token replay / theft** | **Code Fix + Automated Test:** SHA-256 hashed tokens with rotation + reuse detection (`SEC14`). |
| 3 | **Single-device logout killing other devices on stale retry** | **Bug Fixed + Regression Test:** Distinguished rotated-token reuse (`ReplacedByTokenHash != null`) from single-session logout (`C05`). |
| 4 | **Timing-based email enumeration on login** | **Code Fix:** `AuthService.RunDummyPasswordCheck` executes PBKDF2 work when user is missing or external-only. |
| 5 | **Brute-force / credential stuffing** | **Code Fix + Automated Test:** Per-IP sliding-window `RateLimiter` (`SEC01`) + per-account 5-attempt lockout (`B07`). |
| 6 | **Weak / breached passwords & personal-info passwords** | **Code Fix + Automated Test:** Blacklist + email/name similarity check (`A08`). |
| 7 | **Automated registration spam bots** | **Code Fix + Automated Test:** Invisible `website` honeypot field (`AuthenticationFlowTests`). |
| 8 | **Unverified third-party OAuth emails** | **Code Fix:** `AuthService.LoginWithGoogleAsync` rejects `EmailVerified == false`. |
| 9 | **Last-admin lockout / self-demotion** | **Code Fix + Automated Test:** Prevented in `AdminUserService` and `User` domain methods (`F04`, `AdminAndProfileTests`). |
| 10 | **Cross-origin API abuse (CORS)** | **Config + Automated Test:** Explicit `AllowedOrigins` whitelist (`G10`, `SEC21`). |
| 11 | **Response caching of tokens/PII** | **Code Fix + Automated Test:** `SecurityHeadersMiddleware` sets `Cache-Control: no-store` on `/api/auth` & `/api/profile` (`G01`). |
| 12 | **Clickjacking / MIME sniffing** | **Code Fix + Automated Test:** `X-Frame-Options: DENY` and `X-Content-Type-Options: nosniff` (`G01`). |
| 13 | **SQL injection via search/filter inputs** | **Code Review + Automated Test:** EF Core LINQ parameterization verified (`SEC23`). |
| 14 | **HTML injection in SMTP emails** | **Code Review:** `SmtpEmailSender` encodes `fullName` and `code` via `WebUtility.HtmlEncode`. |
| 15 | **Secret exposure in git / `.env`** | **Config Review:** `.env` is gitignored; `.env.example` holds placeholders only; `DotEnvLoader` does not overwrite OS env vars. |
| 16 | **Weak `JWT_SECRET_KEY` at runtime** | **Code Fix:** `JwtTokenService` enforces minimum 32-byte key length and rejects `REPLACE_*` placeholders. |
| 17 | **Concurrent duplicate registration race** | **DB Constraint + Automated Test:** SQL Server unique index on `Email` and `PhoneNumber` prevents duplicates (`H10`). |
| 18 | **Frontend `localStorage` XSS exposure** | **Manual Review / Accepted Risk:** Standard trade-off for pure SPA JWT Bearer architecture; mitigated via short 15m access TTL, `SecurityStamp`, and CSP/encoding hygiene. |
| 19 | **Seeded test credentials in production** | **Manual Review / Recommendation:** Disable or override `DatabaseSeeder` test accounts (`admin@gmail.com` / `student@gmail.com`) via environment flag before production deployment. |
| 20 | **Missing structured SIEM alerting on repeated 401/429s** | **Manual Review:** `ExceptionHandlingMiddleware` and `AuthService` log warnings with `UserId` and `TraceIdentifier`; connect to centralized log sink in production. |

---

## 4. Bug Fix Report

### Bug 1: Single-Session Logout Triggered Global Session Revocation on Retry
- **Description:** When a user had two active sessions (`Session 1` and `Session 2`), logged out of `Session 1`, and `Session 1`'s revoked refresh token was later sent to `POST /api/auth/refresh`, `AuthService.RefreshTokenAsync` treated any `IsRevoked` token as a rotated-token replay and revoked `Session 2` as well.
- **Root Cause:** `AuthService.RefreshTokenAsync` checked `if (existingToken.IsRevoked)` without checking whether `ReplacedByTokenHash` was populated (distinguishing rotation reuse from explicit single-session logout).
- **Impact:** Logging out one browser tab or stale client could unexpectedly sign out the user's other active devices.
- **Changed Files:** [AuthService.cs](backend/Borrowly.Application/Services/AuthService.cs)
- **Fix:** Trigger global `TOKEN_REUSE_DETECTED` revocation only when `existingToken.ReplacedByTokenHash` is non-empty; otherwise return `401 REFRESH_TOKEN_REVOKED` for that token alone.
- **Regression Test:** `SessionAndLogoutIntegrationTests.C05_C08_C09_MultipleSessions_LogoutOnePreservesOther` + `SecurityAuditTests.SEC14_SEC15_SEC16_RefreshTokenReuseDetection_AndPostLogoutPostSuspensionRejection`.

### Bug 2: Hardcoded Rate Limiter Limit Blocked Configurability
- **Description:** `Program.cs` hardcoded `PermitLimit = 15` inside `AuthSensitivePolicy`, preventing per-environment tuning and causing `WebApplicationFactory` `TestServer` tests (which share `null` client IP) to hit `429` after 15 requests.
- **Root Cause:** Missing `IConfiguration` binding for rate-limiter threshold.
- **Changed Files:** [Program.cs](backend/Borrowly.Api/Program.cs)
- **Fix:** Bound `RateLimiting:AuthPermitLimitPerMinute` from configuration with a secure default of `15`.
- **Regression Test:** `SecurityAuditTests.SEC01_BruteForceLogin_TriggersPerIpRateLimiterWith429` (verifies default `15` limit) + all 79 functional/security tests.

### Bug 3: `JwtBearerOptions` Did Not Honor Injected `TimeProvider`
- **Description:** Advancing `IDateTimeProvider` in tests shifted `JwtTokenService` timestamps without shifting `JwtBearerOptions.TimeProvider`, causing `JwtBearer` token validation to reject valid test tokens as not-yet-valid or expired.
- **Root Cause:** `Program.cs` `AddOptions<JwtBearerOptions>` did not wire `IServiceProvider.GetService<TimeProvider>()`.
- **Changed Files:** [Program.cs](backend/Borrowly.Api/Program.cs)
- **Fix:** Wired optional `TimeProvider` from DI into `JwtBearerOptions.TimeProvider`.
- **Regression Test:** `SessionAndLogoutIntegrationTests.C04_Refresh_WithExpiredToken_ReturnsUnauthorized` + `LoginAndPasswordIntegrationTests.B07_B08_B09_Login_LockoutTracksFailures_BlocksDuringWindow_AndUnlocksAfterExpiry`.

---

## 5. Final Execution Report

### 5.1 Test Execution Summary

| Suite | Total | Passed | Failed | Skipped | Blocked |
|---|---|---|---|---|---|
| `Borrowly.Domain.Tests` | 144 | **144** | 0 | 0 | 0 |
| `Borrowly.Application.Tests` | 10 | **10** | 0 | 0 | 0 |
| `Borrowly.Infrastructure.Tests` (SQL Server Express) | 13 | **13** | 0 | 0 | 0 |
| `Borrowly.Api.IntegrationTests` (HTTP + SQL Server Express) | 79 | **79** | 0 | 0 | 0 |
| `frontend` Vitest (`AuthFlows.test.jsx`) | 7 | **7** | 0 | 0 | 0 |
| **Grand Total** | **253** | **253** | **0** | **0** | **0** |

### 5.2 Build & Code Coverage

- **Backend Release Build** (`dotnet build Borrowly.slnx --configuration Release`): **Succeeded** (`0 Warning(s)`, `0 Error(s)`).
- **Frontend Lint & Build** (`npm run lint` + `npm run build`): **Succeeded** (`0` ESLint errors, production bundle built).
- **XPlat Code Coverage (Cobertura via `coverlet.collector`):**
  - `Borrowly.Domain`: **85.0% line / 77.8% branch**
  - `Borrowly.Application`: **80.2% line / 62.6% branch**
  - `Borrowly.Infrastructure`: **94.5% line / 38.9% branch** (includes generated EF migrations)
  - `Borrowly.Api`: **60.2% line / 28.9% branch**

### 5.3 Remaining Considerations

- `DatabaseSeeder` automatically seeds `admin@gmail.com` (`Admin@12345`) and `student@gmail.com` (`Student@12345`) for local testing; ensure seeding is gated or disabled in production environments.
- Live external Gmail SMTP delivery and live Google OAuth browser consent were verified via stubs in CI/automated tests and require valid `SMTP_*` and `GOOGLE_CLIENT_ID` credentials in `.env` for live manual testing.
