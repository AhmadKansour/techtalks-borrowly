# Borrowly — Product Requirements Document (PRD)

**Status:** Active (MVP Foundation & Authentication Complete)  
**Platform:** Web Application (React 19 + ASP.NET Core 10 + SQL Server)

---

## 1. Problem Statement

University students frequently need specialized academic equipment—such as laptops, Arduino/electronics kits, networking hardware, scientific calculators, and course textbooks—for short-term labs, projects, or exams. Purchasing every item individually is costly, while informal peer lending lacks accountability, availability tracking, and structured handover/return records.

**Borrowly** solves this by providing a trusted campus equipment-sharing platform where verified students can list, discover, borrow, and return academic equipment with full auditability and administrative oversight.

---

## 2. Target Personas

| Persona | Role | Primary Goals |
| --- | --- | --- |
| **Student** | `UserRole.Student` | Register with email verification or Google Sign-In, manage profile & active sessions, list owned equipment, request to borrow equipment, confirm handovers/returns |
| **Administrator** | `UserRole.Admin` | Monitor platform user metrics, create/promote/demote users, block/reactivate abusive accounts, soft-delete users while preserving borrowing audit history |

---

## 3. Functional Requirements

### 3.1 Identity, Authentication & Account Lifecycle (Implemented)

- **FR-AUTH-01 (Student Registration):** Public registration creates a `Student` account, normalizes email/phone, enforces password strength and breach checks, and sends a 6-digit verification code via Google SMTP.
- **FR-AUTH-02 (Email Verification):** Unverified local accounts cannot log in until confirming their 6-digit OTP (10-minute expiry, max 5 attempts, 60-second resend cooldown).
- **FR-AUTH-03 (Google OAuth Sign-In/Sign-Up):** Users can authenticate with Google Identity Services; verified Google emails automatically provision `Student` accounts or link matching accounts.
- **FR-AUTH-04 (JWT Login & Refresh Rotation):** Authenticated users receive a 15-minute JWT access token and a 7-day rotating refresh token.
- **FR-AUTH-05 (3-Step Password Reset):** Users can request a 6-digit reset OTP, verify the code, and set + confirm a new password (revoking all active sessions).
- **FR-AUTH-06 (Profile & Active Sessions):** Users can update their name and phone number, change/set their password, inspect active sessions (IP & browser), revoke individual devices, or sign out globally.
- **FR-AUTH-07 (Admin Governance):** Admins can view user stats, search/filter/paginate users, create users, change roles (with self-demotion and last-admin protection), block/unblock accounts with audit reasons, and soft-delete accounts.

### 3.2 Equipment & Borrowing Core Domain (Domain & Database Ready)

- **FR-BORROW-01:** Owners can create, update, and soft-remove equipment listings with category classification and ordered images.
- **FR-BORROW-02:** Borrowers can submit date-bounded borrowing requests (`StartDate <= EndDate`).
- **FR-BORROW-03:** Owners can approve/reject requests; approved bookings cannot overlap (`BorrowingRequest` domain + database constraints).
- **FR-BORROW-04:** Handover and return records track equipment condition, notes, and dispute escalation.

---

## 4. Non-Functional Requirements

| Category | Requirement | Implementation |
| --- | --- | --- |
| **Security** | Password hashing, brute-force resistance, immediate session revocation | PBKDF2 (`PasswordHasher<User>`), 5-attempt lockout, per-IP sliding-window rate limiter, `SecurityStamp` DB check on every JWT request |
| **Privacy & Anti-Enumeration** | Prevent account discovery & secret leakage | Generic error parity on login/forgot-password, dummy PBKDF2 timing protection, `no-store` cache headers |
| **Data Integrity** | Preserve historical lending audit trails | Soft delete on `User` and `Equipment`, `DeleteBehavior.Restrict` FKs, `RowVersion` optimistic concurrency |
| **Portability** | Consistent local & containerized execution | `.env`-driven configuration, EF Core migrations, Docker Compose (`db`, `migrate`, `backend`, `frontend`) |

---

## 5. Scope Boundaries

**In Scope (MVP):** Registration, email OTP verification, Google OAuth, JWT authentication, password recovery, profile & session management, Admin user dashboard, equipment & borrowing domain/persistence.  
**Out of Scope (MVP):** Online payments, courier delivery, real-time in-app chat, public star ratings, and native mobile apps.
