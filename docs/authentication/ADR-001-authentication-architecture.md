# ADR-001: Authentication and Authorization Architecture

**Project:** Borrowly  
**Status:** Accepted  
**Decision Date:** 2026-11-24  
**Target Framework:** .NET 10  
**Frontend:** React  
**Backend:** ASP.NET Core Web API  
**Database:** SQL Server  
**Deployment:** Same Origin  
**Authentication Pattern:** Backend-for-Frontend (BFF)

---

## 1. Context

Borrowly currently has an existing Domain User entity and SQL Server USER table.

The authentication system must support:

- Public student registration.
- Email and password login.
- Secure logout.
- User profile viewing and editing.
- Admin user management.
- Admin creation and role promotion.
- Account suspension and reactivation.
- Secure session management and revocation.
- Future support for mobile applications and external identity providers.

The implementation must preserve the existing domain model, database records, and business rules.

## 2. Final Architectural Decisions

### 2.1 Domain User

Keep `Borrowly.Domain.Entities.User` independent from ASP.NET Core Identity.

Do not inherit from `IdentityUser`.

Preserve the existing roles:

- Student
- Admin

Public registration must always create a Student account.

The client must never be allowed to choose or submit an administrative role during public registration.

### 2.2 ASP.NET Core Identity

Use ASP.NET Core Identity with a custom storage provider implemented in Infrastructure.

The custom provider will integrate Identity with the existing Domain User entity and database.

Implement the required Identity interfaces, including:

- IUserStore
- IUserPasswordStore
- IUserEmailStore
- IUserRoleStore
- IUserLockoutStore
- IUserSecurityStampStore

Implement additional interfaces only when required by the selected Identity workflows.

The implementation must provide:

- Secure password hashing and verification.
- Password validation.
- Failed-login tracking.
- Account lockout.
- Security stamp management.
- Normalized identity lookup.
- Server-controlled role management.

Authentication-specific persistence must be designed without introducing unnecessary authentication concerns into the Domain layer.

### 2.3 BFF Authentication

Use the Backend-for-Frontend pattern for the React web application.

React must not manage access tokens or refresh tokens directly.

The backend will manage browser authentication using ASP.NET Core Cookie Authentication.

Authentication cookies must use appropriate security settings:

- HttpOnly.
- Secure.
- SameSite configured according to the deployment requirements.
- Restricted cookie scope.
- Explicit expiration and renewal policies.

Do not store authentication credentials in localStorage or sessionStorage.

### 2.4 Same-Origin Deployment

React and the ASP.NET Core API will be exposed under the same origin.

Example:

- Frontend: `https://borrowly.com`
- Backend API: `https://borrowly.com/api`

A reverse proxy or equivalent hosting configuration may route API requests to ASP.NET Core while serving React from the same origin.

The frontend and backend remain separate application projects.

This decision simplifies browser cookie handling and reduces cross-origin complexity.

CORS configuration should not be unnecessarily enabled for same-origin browser requests.

### 2.5 CSRF Protection

Cookie-based authentication requires CSRF protection.

All state-changing authenticated operations must be protected through an appropriate antiforgery mechanism.

React must correctly obtain and submit the required antiforgery token.

Do not assume that SameSite cookies alone eliminate all CSRF risks.

### 2.6 Session Management

Authentication sessions must be revocable on the server.

A session must be associated with a specific user and have:

- A unique session identifier.
- Creation timestamp.
- Expiration timestamp.
- Revocation state.
- User association.

The implementation should use a persistent server-side ticket/session store, such as a database-backed implementation of ASP.NET Core's `ITicketStore`, or an equivalent design.

The selected implementation must support:

- Logout of the current session.
- Revocation of all sessions belonging to a suspended user.
- Rejection of expired or revoked sessions.
- Session invalidation after relevant security changes.

The system must not rely exclusively on deleting a browser cookie to invalidate a session.

### 2.7 OpenIddict

OpenIddict is intentionally deferred.

It is not required for the current same-origin BFF browser authentication workflow.

Reconsider OpenIddict when Borrowly introduces:

- Native mobile applications.
- OAuth 2.0 / OpenID Connect clients.
- Authorization Code Flow with PKCE.
- External identity provider integrations.
- Independent third-party clients.

Future mobile authentication should use an appropriate OAuth/OIDC flow rather than reusing browser session cookies.

### 2.8 External Authentication Providers

Google and Microsoft authentication are outside the current implementation scope.

Future external identities must be securely linked to existing Borrowly accounts.

External authentication must not create duplicate accounts or grant administrative roles automatically.

---

## 3. Authorization Rules

| Operation                          | Student | Admin          |
| ---------------------------------- | ------- | -------------- |
| Public registration                | Yes     | Not applicable |
| Login                              | Yes     | Yes            |
| View own profile                   | Yes     | Yes            |
| Edit own profile                   | Yes     | Yes            |
| List all users                     | No      | Yes            |
| Add users through admin management | No      | Yes            |
| Suspend users                      | No      | Yes            |
| Reactivate users                   | No      | Yes            |
| Promote users to Admin             | No      | Yes            |
| Manage user roles                  | No      | Yes            |

All authorization decisions must be enforced by the backend.

Frontend visibility rules are not a security boundary.

Administrative operations must use explicit authorization policies.

---

## 4. Suspension and Revocation

When an administrator suspends an account:

1. The domain suspension operation must execute.
2. Future login attempts must be rejected.
3. Existing server-side sessions must be revoked.
4. Subsequent requests using revoked sessions must be rejected.
5. The suspension reason and audit information must be preserved.

The implementation must consider concurrent requests and ensure that a suspended account cannot continue using a previously issued session.

---

## 5. Registration and Login

### Registration

Required fields:

- Full Name.
- Email.
- Phone Number.
- Password.
- Confirm Password.

Validation must happen on the backend.

The system must enforce the existing domain validation rules and database uniqueness constraints.

Registration must assign the Student role on the server.

### Login

Required fields:

- Email.
- Password.

The system must:

- Normalize the email.
- Verify the password securely.
- Reject suspended accounts.
- Enforce lockout policies.
- Avoid exposing whether an email address exists through unnecessarily detailed error messages.
- Establish a secure browser session after successful authentication.

---

## 6. Database Strategy

Preserve the existing USER table and all existing records.

New authentication persistence must be introduced through new EF Core migrations.

Do not modify historical migrations or recreate existing tables.

Before implementation, determine the exact persistence requirements for:

- Security stamps.
- Lockout information.
- Authentication sessions.
- Session revocation.
- Any required concurrency metadata.

Avoid duplicating data unnecessarily.

Database constraints must continue to enforce unique email and phone numbers.

---

## 7. Testing Strategy

Maintain the existing test projects:

- Borrowly.Domain.Tests
- Borrowly.Infrastructure.Tests

Add:

- Borrowly.Application.Tests
- Borrowly.Api.Tests

Required coverage:

### Domain Tests

- User construction.
- Email and phone normalization.
- Suspension and reactivation.
- Existing business rules.

### Application Tests

- Registration.
- Login orchestration.
- Profile operations.
- Administrative user management.
- Role promotion.
- Suspension workflows.

### Infrastructure Tests

- Custom Identity Store.
- Password hashing and verification.
- Lockout persistence.
- Security stamp persistence.
- Session persistence and revocation.
- EF Core migration compatibility.

### API Integration and Security Tests

- Login and logout.
- Registration.
- Cookie security configuration.
- CSRF protection.
- Unauthorized and forbidden requests.
- Student versus Admin access.
- Suspended-account rejection.
- Session revocation.
- Admin-only role assignment.
- Invalid and expired sessions.

Tests must include positive, negative, boundary, and failure scenarios.

---

## 8. Security Requirements

- Never store plaintext passwords.
- Never log passwords, authentication cookies, or secrets.
- Use HTTPS in production.
- Protect authentication endpoints against brute-force attempts.
- Use generic authentication failure responses.
- Apply least-privilege authorization.
- Validate all input on the server.
- Protect cookie-authenticated state-changing operations against CSRF.
- Keep secrets outside source control.
- Audit sensitive administrative operations.
- Avoid exposing sensitive user information in API responses.

---

## 9. Consequences

### Benefits

- Preserves the existing Domain model.
- Preserves the existing USER table and data.
- Avoids a duplicate Identity user table.
- Uses established password and cookie authentication mechanisms.
- Supports secure browser session management.
- Simplifies same-origin frontend/backend communication.
- Leaves a clear path for future mobile authentication.

### Costs and Risks

- Custom Identity storage requires careful implementation.
- Persistent session revocation introduces additional storage and validation work.
- BFF requires correct cookie and antiforgery configuration.
- Same-origin hosting requires reverse-proxy or equivalent deployment configuration.
- Future mobile authentication will require an additional OAuth/OIDC implementation phase.

These costs are accepted.

---

## 10. Implementation Phases

1. Architecture and documentation.
2. Identity custom storage integration.
3. Password management and account security.
4. BFF cookie authentication and session persistence.
5. Registration, login, and logout.
6. Profile management.
7. Admin user management and authorization.
8. Security and integration testing.
9. Documentation and pull request preparation.

Each phase must be tested before proceeding.

## 11. Implementation Constraints

- Do not break existing domain behavior.
- Do not rename Student or Admin.
- Do not modify historical migrations.
- Do not accept role assignment from public registration.
- Do not introduce OpenIddict into the current web implementation without a new architectural decision.
- Do not introduce unnecessary dependencies.
- Do not use insecure browser token storage.
- Do not implement authentication without integration and security tests.
- Preserve the existing feature branch and avoid unrelated database-branch changes.

**Final Decision: Accepted.**

Borrowly will use ASP.NET Core Identity with a custom storage provider, BFF-based cookie authentication, server-side revocable sessions, and Same-Origin deployment for the current React web application.
