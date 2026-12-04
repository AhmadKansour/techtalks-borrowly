# Borrowly — Full MVP Completion Report

**Branch:** `feature/complete-mvp`  
**Status:** Complete (Not merged into `main`)  

---

## 1. Executive Summary

Borrowly's end-to-end campus equipment borrowing MVP is now complete across the Domain, Application, Infrastructure, API, React Frontend, Automated Tests, and Documentation layers.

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
   - SQL Server filtered unique index prevents concurrent approvals on the same equipment (`409 Conflict`).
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
| Backend Domain Tests | `dotnet test Borrowly.slnx --configuration Release` | **146 / 146 passed** |
| Backend Application Tests | `dotnet test Borrowly.slnx --configuration Release` | **10 / 10 passed** |
| Backend Infrastructure Tests | `dotnet test Borrowly.slnx --configuration Release` | **15 / 15 passed** |
| Backend API Integration Tests (SQL Server) | `dotnet test Borrowly.slnx --configuration Release` | **114 / 114 passed** |
| **Total Backend** | `dotnet test Borrowly.slnx --configuration Release` | **285 / 285 passed** |
| Frontend Vitest Suite | `npm test -- --run` | **158 / 158 passed** (13 / 13 files) |
| Frontend ESLint | `npm run lint` | **0 errors, 0 warnings** |
| Frontend Production Build | `npm run build` | **Succeeded** |
