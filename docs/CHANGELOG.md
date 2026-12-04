# Borrowly — Project Changelog

**Project:** Borrowly  
**Last Updated:** 2026-12-05

This document tracks major engineering milestones across Borrowly's domain, database, authentication, frontend, and QA campaigns.

---

## Development History

| Version | Date | Milestone | Status | Documentation |
| --- | --- | --- | --- | --- |
| **1.0** | 2026-11-19 | Domain Foundation (`User`, `Equipment`, `BorrowingRequest`, `HandoverRecord`, `ReturnRecord`) | **Completed** | [CHANGELOG_V1.md](changes/CHANGELOG_V1.md) |
| **2.0** | 2026-11-20 | Database Foundation (EF Core 10, SQL Server, Constraints, Concurrency, Docker, CI) | **Completed** | [CHNAGELOG_V2.md](changes/CHNAGELOG_V2.md), [database/](database/README.md) |
| **3.0** | 2026-11-23 | Responsive Login & Registration UI | **Completed** | [frontend/ARCHITECTURE.md](frontend/ARCHITECTURE.md) |
| **4.0** | 2026-11-25 | Full JWT Auth, Google OAuth, Password Reset, Admin Dashboard & Security QA | **Completed** | [AUTHENTICATION.md](backend/AUTHENTICATION.md), [report_test_backend.md](report_test_backend.md) |
| **5.0** | 2026-12-04 | Full Borrowing MVP (Handover, Return, Disputes, Admin Resolution, Equipment Edit/Remove) | **Merged into main** | [MVP_COMPLETION_REPORT.md](MVP_COMPLETION_REPORT.md) |

---

## Version 4.0 Highlights — Authentication, Security & QA (2026-11-25)

- **Backend Authentication & Governance:** Implemented JWT Bearer + rotating SHA-256 refresh tokens, `SecurityStamp` validation on every request, Google SMTP 6-digit email verification & 3-step password reset, Google OAuth 2.0 ID token sign-in, active device session revocation, and Admin user management APIs.
- **Database Evolution:** Added migrations `20261124182750_AddAuthenticationAndEmailVerification` and `20261124203325_AddExternalAuthAndSessionMetadata` (`REFRESH_TOKEN`, `EMAIL_VERIFICATION_CODE`, `AuthProvider`, `ExternalProviderId`, filtered unique indexes).
- **Security Hardening:** Added `SecurityHeadersMiddleware`, per-IP sliding-window rate limiting, common/personal-info password rejection, timing-attack dummy PBKDF2 login check, and registration bot honeypot.
- **Frontend Integration:** Integrated `/login`, `/register`, `/verify-email`, `/forgot-password`, `/profile`, and `/admin` with Axios single-flight refresh interceptors and `ProtectedRoute` guards.
- **Verification:** 253/253 automated tests passing (144 Domain, 10 Application, 13 Infrastructure, 79 HTTP API & Security Integration, 7 Frontend Vitest) + Release build & ESLint clean. See [report_test_backend.md](report_test_backend.md).

---

## Version 5.0 Highlights - Borrowing MVP and Integration

- Implemented borrowing request submission, approval, rejection and cancellation.
- Added dual-party handover and return confirmations.
- Added dispute reporting, administrator resolution and return finalization.
- Integrated equipment editing and soft removal.
- Strengthened duplicate request and double-booking prevention.
- Added optimistic concurrency protection for lifecycle mutations.
- Fixed frontend dispute error handling and admin tab loading behavior.
- Verified 297 backend tests and 163 frontend tests.
- Completed 90 manual borrowing lifecycle verification scenarios.
- PR #14 passed remote CI and was merged into main (47691b6).
- Final runtime, security and deployment verification continue in Sprint 4.
