# Borrowly — Full MVP Completion Report

**Branch:** `main` (merged from `feature/complete-mvp`)
**Status:** Implemented, verified and merged into main through PR #14. Final project acceptance pending.

---

## 1. Executive Summary

Borrowly's end-to-end campus equipment borrowing MVP has been implemented across the Domain, Application, Infrastructure, API, React Frontend, Automated Tests, and Documentation layers.

Students can register (email OTP or Google OAuth), list and manage equipment, submit borrowing requests, approve/reject/cancel requests, execute **dual-party handover confirmation**, execute **dual-party return confirmation**, report **return disputes**, and have **administrators** resolve disputes and finalize returns to restore equipment availability.

---

## 2. End-to-End MVP Lifecycle

1. **Authentication & Accounts**
   - Email/password registration with 6-digit email OTP verification, Google OAuth 2.0, 3-step Forgot Password, JWT access + refresh tokens, active session revocation, and profile updates.
2. **Equipment Catalog & Ownership**
   - Browse & filter equipment by category and availability (`GET /api/v1/equipment`).
   - Create (`POST /api/v1/equipment`), edit (`PUT /api/v1/equipment/{id}`), and soft-remove (`DELETE /api/v1/equipment/{id}`) own equipment from `EquipmentDetails.jsx` and `CreateEquipment.jsx`.
3. **Borrowing Request & Decision**
   - Student submits borrowing request (`POST /api/v1/borrowing-requests`), views outgoing/incoming requests, and Owner approves (`POST .../approve`) or rejects (`POST .../reject`), or Borrower cancels (`POST .../cancel`).
   - SQL Server filtered unique indexes prevent multiple active borrowings for the same equipment and duplicate pending requests from the same borrower (`409 Conflict`).
   - Borrowing requests and approvals enforce a maximum duration of 90 days.
   - Approval rejects equipment that has been removed or is unavailable.
4. **Dual-Party Handover Confirmation**
   - Endpoint: `POST /api/v1/borrowing-requests/{id}/handover/confirm`
   - Either Borrower or Owner confirms first (`HandoverRecord.ConfirmByBorrower()` / `ConfirmByOwner()`).
   - Once **both** parties confirm, `BorrowingRequest.Status` transitions from `Approved` → `HandedOver` and `Equipment.AvailabilityStatus` transitions from `Available` → `OnLoan`.
   - Duplicate confirmation by the same party or non-participant access is rejected (`409 Conflict` / `403 Forbidden`).
5. **Dual-Party Return Confirmation & Disputes**
   - Return confirmation endpoint: `POST /api/v1/borrowing-requests/{id}/return/confirm`
   - Once **both** parties confirm, `BorrowingRequest.Status` transitions from `HandedOver` → `Returned` and `Equipment.AvailabilityStatus` transitions back to `Available`.
   - Dispute reporting endpoint: `POST /api/v1/borrowing-requests/{id}/dispute` (`OpenDisputeRequest { reason }`).
   - Opening a dispute sets `ReturnRecord.DisputeStatus = Open` and blocks normal return confirmation (`409 Conflict`) until an administrator resolves it.
6. **Administrator Dispute Resolution & Return Finalization**
   - `GET /api/admin/disputes` — lists all disputed borrowing requests (open disputes prioritized).
   - `POST /api/admin/disputes/{requestId}/resolve` — records `ResolutionNote`, sets `DisputeStatus = Resolved`, and optionally finalizes the return immediately (`FinalizeReturnByAdmin`, `Status = Returned`, `Equipment = Available`).
   - `POST /api/admin/disputes/{requestId}/finalize` — finalizes a resolved dispute separately if `finalizeReturn` was `false`.
   - Wired into the **Return Disputes** tab in `AdminDashboard.jsx`.

---

## 3. Key Files Added or Updated

### Backend
- `backend/Borrowly.Infrastructure/Persistence/UnitOfWork.cs` (lifecycle concurrency protection and conflict handling)
- `backend/Borrowly.Application/DTOs/Borrowing/BorrowingResponse.cs` (nullable handover/return/dispute fields)
- `backend/Borrowly.Application/DTOs/Borrowing/OpenDisputeRequest.cs`
- `backend/Borrowly.Application/DTOs/Borrowing/ResolveDisputeRequest.cs`
- `backend/Borrowly.Application/Mappings/BorrowingMapper.cs`
- `backend/Borrowly.Application/Common/Interfaces/IBorrowingRepository.cs`
- `backend/Borrowly.Application/Common/Interfaces/BorrowingService.cs`
- `backend/Borrowly.Infrastructure/Persistence/Repositories/BorrowingRepository.cs`
- `backend/Borrowly.Application/Services/BorrowingService.cs`
- `backend/Borrowly.Api/Controllers/BorrowingController.cs`
- `backend/Borrowly.Api/Controllers/AdminDisputesController.cs`

### Frontend
- `frontend/src/services/borrowing.js`
- `frontend/src/services/equipment.js`
- `frontend/src/components/BorrowingRequestCard.jsx`
- `frontend/src/pages/OutgoingRequests.jsx`
- `frontend/src/pages/IncomingRequests.jsx`
- `frontend/src/pages/EquipmentDetails.jsx`
- `frontend/src/pages/AdminDashboard.jsx`
- `frontend/src/styles/equipment.css`
- `frontend/src/styles/appPages.css`

### Tests
- `tests/Borrowly.Api.IntegrationTests/Functional/HandoverReturnAndDisputeTests.cs`
- `frontend/src/__tests__/HandoverReturnDispute.test.jsx`

---

## 4. Automated Verification Results

| Suite | Command | Result |
| --- | --- | --- |
| Backend API Integration Tests (SQL Server) | `dotnet test Borrowly.slnx` | **126 / 126 passed** |
| Lifecycle Integration Tests (included above) | `dotnet test tests/Borrowly.Api.IntegrationTests --filter "FullyQualifiedName~HandoverReturnAndDisputeTests"` | **10 / 10 passed in full suite** |
| **Total Backend** | `dotnet test Borrowly.slnx --logger "console;verbosity=minimal"` | **297 / 297 passed** |
| Frontend Vitest Suite | `npm.cmd --prefix frontend run test` | **163 / 163 passed** (13 / 13 files) |
| Frontend ESLint | `npm.cmd --prefix frontend run lint` | **Passed** |
| Frontend Production Build | `npm.cmd --prefix frontend run build` | **Succeeded** |
| **Total Automated Tests** | Backend and frontend suites | **460 / 460 passed** |

Two existing xUnit2031 analyzer warnings remain non-blocking.

---

## 5. Sprint 3 Integration and Hardening

### Backend

- Prevented duplicate pending borrowing requests using a filtered unique database index.
- Preserved database-level protection against concurrent borrowing approvals.
- Extended borrowing request RowVersion protection to handover and return record mutations.
- Converted conflicting lifecycle record insertions into controlled HTTP 409 responses.
- Added four concurrent API regression tests and two deterministic stale-version tests.
- Verified persisted database state and rollback behavior after rejected operations.

### Frontend

- Fixed the loading regression when clicking the active admin disputes tab.
- Preserved borrowing request lists when dispute submission fails.
- Preserved dispute form input and enabled retry after failed submissions.
- Added five frontend regression tests.

---

## 6. Manual End-to-End Verification

| Workflow | Result |
| --- | --- |
| Borrowing request submission | 12 / 12 passed |
| Owner approval and rejection | 22 / 22 passed |
| Double-booking prevention | 17 / 17 passed |
| Handover and return lifecycle | 17 / 17 passed |
| Dispute reporting and admin resolution | 22 / 22 passed |
| **Total** | **90 / 90 passed** |

These scenarios were completed during Sprint 3 manual testing.

---

## 7. Remaining Verification and Sprint 4 Scope

- PR #14 review, remote CI verification and merge into main completed (47691b6).
- Complete targeted manual equipment edit and removal verification.
- Verify concurrent equipment removal versus borrowing approval.
- Verify Google OAuth end to end.
- Verify the complete Docker Compose runtime.
- Complete final security, authorization and responsive usability reviews.
- Validate deployment readiness and database migrations.
- Finalize project documentation, demo and internship submission.

The current results establish local verification of the tested functionality. They do not constitute production deployment or final project acceptance.

Payments, delivery, chat, reviews and native mobile applications remain outside the approved MVP scope.
