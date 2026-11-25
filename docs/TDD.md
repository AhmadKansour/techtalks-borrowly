# Borrowly — Technical Design Document (TDD)

**Status:** Approved & Implemented (Authentication + Core Database Foundation)  
**Target Stack:** .NET 10 (ASP.NET Core Web API, EF Core 10), SQL Server 2022 / Express, React 19 + Vite 8

---

## 1. Architectural Philosophy & Why Decisions Were Made

Borrowly follows **Clean Architecture** combined with **Domain-Driven Design (DDD) invariants** on the backend and a **modular SPA architecture** on the frontend.

### 1.1 Why Clean Architecture (4 Layers)

```text
Borrowly.Api (HTTP, JWT Middleware, Rate Limiting, Controllers, .env Loader)
      │
      ▼
Borrowly.Application (Use-Case Services, DTOs, Validators, Repository/Platform Interfaces)
      │
      ▼
Borrowly.Domain (Entities, Enums, Business Invariants — Zero External Dependencies)
      ▲
      │
Borrowly.Infrastructure (EF Core DbContext, SQL Server Repositories, PBKDF2, JWT, Google Auth, SMTP)
```

- **Why:** Business rules (`User.Suspend`, `User.UpdateRole`, `BorrowingRequest` overlap rules, `RefreshToken` revocation) live inside `Borrowly.Domain` with private setters and guard methods, making invalid states impossible regardless of whether a call comes from HTTP, a background seeder, or a unit test.
- **Why Dependency Inversion:** `Borrowly.Application` defines `IUserRepository`, `IEmailSender`, `IGoogleTokenValidator`, `IJwtTokenService`, and `IUnitOfWork`, allowing full unit testing with in-memory fakes (`Borrowly.Application.Tests`) while swapping real SQL Server, SMTP, and Google OIDC in production.

### 1.2 Why JWT Bearer + Rotating Refresh Tokens + `SecurityStamp` (Instead of Pure Cookies or Stateless-Only JWT)

- **Why JWT Bearer + Refresh Rotation:** Works uniformly across browser SPAs, future mobile clients, and API tooling, and eliminates ambient cookie CSRF vectors (no auth cookies are emitted).
- **Why `SecurityStamp` DB Validation (`OnTokenValidated`):** Standard stateless JWTs cannot be revoked before expiry. Validating `security_stamp` against SQL Server on each authenticated request closes the 15-minute revocation window immediately when a user logs out globally, changes/resets their password, changes role, or gets suspended.
- **Why Refresh Token Reuse Detection:** Refresh tokens are 64-byte CSPRNG secrets stored as SHA-256 hashes. Presenting an already-rotated token (`ReplacedByTokenHash != null`) signals token theft and immediately revokes all active sessions for that user, whereas presenting a single-session logged-out token (`ReplacedByTokenHash == null`) safely returns `401` without disrupting other active devices.

### 1.3 Why SQL Server + EF Core 10 with Explicit Fluent Configurations

- Relational integrity (`Restrict` foreign keys, unique filtered indexes for nullable `PhoneNumber` and `(AuthProvider, ExternalProviderId)`, `datetime2` precision, and `rowversion` optimistic concurrency) is enforced at **both** the Domain layer and the SQL Server schema level.
- See [database/decisions/](database/decisions/ADR-001-SQL-SERVER-AND-EF-CORE.md) for the six dedicated database ADRs.

---

## 2. Core End-to-End Flows

### 2.1 Registration & Email Verification

```mermaid
sequenceDiagram
    participant U as React Client
    participant API as AuthController / AuthService
    participant DB as SQL Server
    participant SMTP as Google SMTP

    U->>API: POST /api/auth/register
    API->>API: Check honeypot, normalize email/phone, validate password strength & blacklist
    API->>DB: BeginTransaction -> Insert User (Role=Student) -> SaveChanges
    API->>DB: Insert 6-digit HMAC-SHA256 EmailVerificationCode
    API->>SMTP: SendEmailVerificationCodeAsync (STARTTLS 587)
    alt SMTP succeeds
        API->>DB: CommitTransaction
        API-->>U: 201 Created (RequiresEmailVerification=true)
    else SMTP fails
        API->>DB: RollbackTransaction
        API-->>U: 400 BadRequest (atomic rollback)
    end
```

### 2.2 Login, Token Refresh & Reuse Detection

1. `POST /api/auth/login` normalizes email, runs a dummy PBKDF2 check on unknown/external-only accounts (mitigating timing enumeration), checks `IsLockedOut`, verifies PBKDF2 hash, enforces `IsSuspended` and `IsEmailVerified`, and persists a hashed `RefreshToken` with `CreatedByIp` and `UserAgent`.
2. `POST /api/auth/refresh` hashes the presented token, checks revocation/expiry/user status, revokes the old token (`ReplacedByTokenHash = newHash`), and issues a new JWT + refresh token pair.

### 2.3 Google OAuth 2.0 Sign-In

1. Frontend fetches `GET /api/auth/providers` (`{ googleEnabled, googleClientId }`) and renders Google Identity Services.
2. Google returns a signed OIDC ID Token (`credential`), which is sent to `POST /api/auth/google`.
3. `GoogleTokenValidator` validates signature, `Audience`, `Issuer`, and expiry via `GoogleJsonWebSignature.ValidateAsync`.
4. `AuthService` links an existing verified account or provisions a new `Student` via `User.CreateExternalUser(...)` (nullable `PhoneNumber`, `IsEmailVerified = true`).

---

## 3. Infrastructure, Docker & CI/CD

### 3.1 Container Topology (`docker-compose.yml`)

| Service | Image / Build | Port | Role |
| --- | --- | --- | --- |
| `db` | `mcr.microsoft.com/mssql/server:2022-latest` | `1433` | Persistent SQL Server with `sqlcmd` healthcheck |
| `migrate` | `docker/migrations.Dockerfile` | — | Applies EF Core migrations before API startup |
| `backend` | `backend/Borrowly.Api/Dockerfile` | `8080` | ASP.NET Core 10 API |
| `frontend` | `frontend/Dockerfile` | `5173` | React + Vite frontend |

### 3.2 Continuous Integration (`.github/workflows/ci.yml`)

Runs on pushes and PRs to `main`, `feature/**`, and `fix/**`:
- **Frontend Job (Node 22):** `npm ci` -> `npm run lint` -> `npm run build`.
- **Backend Job (.NET 10 + SQL Server 2022 service):** `dotnet tool restore` -> `dotnet restore Borrowly.slnx` -> `dotnet build --configuration Release` -> `dotnet test Borrowly.slnx --configuration Release`.
