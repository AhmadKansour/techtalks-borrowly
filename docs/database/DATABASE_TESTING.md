# Borrowly — Database Testing & Verification Guide

**Last Updated:** 2026-11-24  
**Status:** 100% Fully Implemented, Executed, and Verified (67/67 Infrastructure Tests, 132/132 Domain Tests Passing — Total 199 Tests)

---

## 1. Overview & Purpose

This document provides comprehensive documentation of the database testing architecture, real seed data utilities, and the complete catalog of **50 End-to-End Business Rule Integration Tests** designed around realistic user workflows between **User A (Lender / Equipment Owner)**, **User B (Borrower)**, **User C (Competitor / Peer Borrower)**, and **Admin**.

It details:
- SQL Server integration test execution environment.
- Automated batch seeding script (`seed-database.bat`) and idempotent SQL data (`seed-data.sql`).
- Complete catalog of 50 business rule scenarios, covering happy paths, negative tests, state machines, filtered indexes, soft deletion boundaries, concurrency conflicts, suspension policies, and dispute resolution.
- Live test execution results confirming 100% pass rate.

---

## 2. Test Environment & Architecture

- **Framework:** .NET 10 (C# 13)
- **Test Framework:** xUnit 2.9 + VSTest Runner
- **ORM:** Entity Framework Core 10 (SQL Server Provider)
- **Database Engine:** Microsoft SQL Server 2022 / SQL Server Express
- **Isolation Strategy:** Dynamic per-fixture database generation (`Borrowly_IntegrationTests_{GUID}`) with automatic migration execution upon fixture initialization and automatic database drop upon disposal.
- **Protection:** Prevents accidental modification or deletion of the shared development database (`BorrowlyDb`).

### Environment Configuration:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
```

---

## 3. Seed Data & Automation Scripts

### 3.1 Script Files
The repository includes dedicated batch and SQL files located in `scripts/database/`:

1. **`scripts/database/seed-database.bat`**:
   - Automated batch script designed to populate the main database (`BorrowlyDb`).
   - Automatically detects SQLCMD utility and checks SQL Server availability.
   - Automatically checks and applies any pending EF Core migrations before inserting data.
   - Executes `seed-data.sql` with full `-I` (QUOTED_IDENTIFIER) support.
   - Can be run directly:
     ```cmd
     scripts\database\seed-database.bat
     ```

2. **`scripts/database/seed-data.sql`**:
   - Idempotent SQL script populating realistic sample records:
     - **Users:** Admin (Sarah Connor), Alice Smith (Lender), Bob Jones (Borrower), Charlie Brown (Student), Dave Miller (Suspended student with admin suspension record).
     - **Categories:** Laptops & Computing, Cameras & Photography, Audio & Microphones, Lab & Measuring Tools, Projectors & Displays.
     - **Equipment:** Dell XPS 15, Sony Alpha A7 IV, Rode Wireless GO II, Rigol Oscilloscope, Epson Projector (Decommissioned/Soft-deleted).
     - **Equipment Images:** Front, side, and component product images with ordering.
     - **Transactions:** HandedOver active loan, Completed past returned loan, Pending loan request.
     - **Handover & Return Records:** Real handover confirmations and return records.

---

## 4. Complete Catalog of 50 Business Rule Test Cases

The test suite in `tests/Borrowly.Infrastructure.Tests/BusinessRules/UserScenarioBusinessRuleTests.cs` implements 50 realistic user activity test cases:

| ID | Test Method Name | Scenario & Business Rule Tested | Actors | Category | Outcome |
|---|---|---|---|---|---|
| **TC01** | `TC01_UserRegistration_HappyPath_PersistsValidStudentAndAdmin` | Valid registration of student and admin accounts; ensures BCrypt password hash length and role enum conversion to string in SQL Server. | Student, Admin | User Management | **Passed** |
| **TC02** | `TC02_UserRegistration_Negative_RejectsInvalidEmailFormat` | Validates email syntax (`not-an-email`, `user@`, `@borrowly.test`) and ensures domain rejects malformed emails. | Unregistered User | Validation / Negative | **Passed** |
| **TC03** | `TC03_UserRegistration_Negative_RejectsDuplicateEmailAndPhoneNumber` | User B attempts to register using User A's already registered email or phone number. Verified by SQL Server UNIQUE indexes (`IX_USER_Email`, `IX_USER_PhoneNumber`). | User A, User B | Constraint / Security | **Passed** |
| **TC04** | `TC04_EquipmentListing_HappyPath_OwnerListsEquipmentWithImages` | User A creates a category and lists a camera with multiple images and display orders. Foreign keys and associations verified. | User A | Listing / Equipment | **Passed** |
| **TC05** | `TC05_EquipmentListing_Negative_RejectsNegativeDisplayOrderInDatabase` | Attempt to insert an image with `DisplayOrder < 0` directly via SQL is blocked by check constraint `CK_EQUIPMENT_IMAGE_DisplayOrder`. | Database Check | Constraint / Integrity | **Passed** |
| **TC06** | `TC06_BorrowingRequest_HappyPath_UserBRequestsUserAEquipment` | User B creates a borrowing request for 7 days. Status is set to `Pending`, and decision timestamps are null. | User A, User B | Request Lifecycle | **Passed** |
| **TC07** | `TC07_BorrowingRequest_Negative_PreventsSelfBorrowingByEquipmentOwner` | **Negative Activity:** User A attempts to borrow their own equipment. Business rule detects `borrowerId == equipment.OwnerId` and blocks self-borrowing. | User A (Self) | Unlogical Activity | **Passed** |
| **TC08** | `TC08_BorrowingLifecycle_HappyPath_OwnerApprovesPendingRequest` | User A approves User B's request for 5 days. State transitions to `Approved`, `DecidedAt` is recorded, and `ApprovedDurationDays` is saved. | User A, User B | Request Lifecycle | **Passed** |
| **TC09** | `TC09_BorrowingLifecycle_HappyPath_OwnerRejectsPendingRequest` | User A rejects User B's pending request. State transitions to `Rejected` and `DecidedAt` is recorded. | User A, User B | Request Lifecycle | **Passed** |
| **TC10** | `TC10_BorrowingLifecycle_Negative_CannotApproveOrRejectNonPendingRequest` | User A attempts to re-approve or reject a request that is already Rejected, Cancelled, or Completed. Throws `InvalidOperationException`. | User A | State Machine / Negative | **Passed** |
| **TC11** | `TC11_BorrowingLifecycle_HappyPath_BorrowerCancelsPendingOrApprovedRequest` | User B cancels their request before handover takes place. Status transitions to `Cancelled` and `CancelledAt` timestamp is recorded. | User B | Request Lifecycle | **Passed** |
| **TC12** | `TC12_BorrowingFilteredIndex_EnforcesSingleActiveBorrowingPerEquipment` | User B has an `Approved` request. User C attempts to have an `Approved` request for the same equipment at the same time. SQL Server unique filtered index `[Status] IN ('Approved', 'HandedOver')` throws `DbUpdateException`. | User B, User C | Concurrency / DB Index | **Passed** |
| **TC13** | `TC13_HandoverFlow_HappyPath_RequiresBothBorrowerAndOwnerConfirmation` | User B confirms receipt of item, but handover is not marked complete until User A (Owner) also confirms. Once both confirm, `CompletedAt` is populated, request becomes `HandedOver`, and equipment status becomes `OnLoan`. | User A, User B | Handover Workflow | **Passed** |
| **TC14** | `TC14_HandoverFlow_Negative_RejectsPrematureOrDuplicateConfirmation` | User B attempts to confirm handover twice, or confirm after handover is already completed. System rejects duplicate actions with `InvalidOperationException`. | User B | Workflow / Negative | **Passed** |
| **TC15** | `TC15_EquipmentRemoval_Negative_OwnerCannotRemoveEquipmentWhileOnLoan` | User A attempts to remove their equipment while it is actively on loan to User B. System blocks removal with `InvalidOperationException`. | User A, User B | Soft Delete / Business Rule | **Passed** |
| **TC16** | `TC16_EquipmentRemoval_AdminOverride_AdminCanSoftDeleteEquipmentOnLoan` | Equipment on loan suffers an urgent safety recall. Admin invokes `RemoveByAdmin()` to soft-delete the equipment immediately. Verified `IsRemoved=1`, `RemovedByUserId=AdminId`, `RemovedAt` set. | Admin, User B | Admin Override | **Passed** |
| **TC17** | `TC17_EquipmentRemoval_Negative_CannotModifyOrBorrowSoftDeletedEquipment` | Attempting to update details or mark soft-deleted equipment as on loan is strictly blocked. | User A | Soft Delete / Integrity | **Passed** |
| **TC18** | `TC18_ReturnFlow_HappyPath_BothPartiesConfirmReturnAndRestoresEquipmentAvailability` | Normal return workflow: User B confirms return, User A confirms return. `ReturnRecord.CompletedAt` is set, request becomes `Returned`, and equipment is marked `Available` again. | User A, User B | Return Workflow | **Passed** |
| **TC19** | `TC19_DisputeAndAdminFinalization_DisputeBlocksReturnUntilAdminResolvesAndFinalizes` | User A reports damaged item and opens a dispute (`DisputeStatus = Open`). Normal return confirmation is blocked. Admin resolves the dispute with a resolution note, then executes `FinalizeReturnByAdmin()`. Verified `FinalizedByAdminId` is recorded. | User A, User B, Admin | Dispute Resolution | **Passed** |
| **TC20** | `TC20_OptimisticConcurrency_DetectsConflictingConcurrentUpdates` | Two concurrent users/threads load the same equipment. User A modifies and saves (advancing `RowVersion`). User B attempts to modify with stale `RowVersion`. EF Core throws `DbUpdateConcurrencyException`. | User A, User B | Concurrency Control | **Passed** |
| **TC21** | `TC21_UserSuspension_AdminCanSuspendStudentWithValidReason` | Admin suspends a student account with a valid reason. Checks `IsSuspended=true`, `SuspendedByUserId=AdminId`, `SuspensionReason` saved. | Admin, Student | User Suspension | **Passed** |
| **TC22** | `TC22_UserSuspension_Negative_AdminCannotSuspendAnotherAdmin` | Admin attempts to suspend another administrator account. System rejects with `InvalidOperationException`. | Admin 1, Admin 2 | Authorization / Negative | **Passed** |
| **TC23** | `TC23_UserSuspension_Negative_AdminCannotSuspendSelf` | Admin attempts to suspend their own account. System rejects self-suspension with `InvalidOperationException`. | Admin (Self) | Unlogical Activity | **Passed** |
| **TC24** | `TC24_UserSuspension_Negative_NonAdminCannotSuspendUser` | Student User B attempts to suspend student User A. System rejects non-admin action with `InvalidOperationException`. | User A, User B | Security / Role Check | **Passed** |
| **TC25** | `TC25_UserSuspension_Negative_CannotSuspendAlreadySuspendedUser` | Admin attempts to suspend an already suspended account a second time. Throws `InvalidOperationException`. | Admin, Student | State Invariant | **Passed** |
| **TC26** | `TC26_UserSuspension_ReactivateSuspendedUserRestoresActiveStatus` | Reactivating a suspended account clears `IsSuspended`, `SuspensionReason`, and suspension metadata. | Admin, Student | Account Lifecycle | **Passed** |
| **TC27** | `TC27_UserSuspension_Negative_CannotReactivateNonSuspendedUser` | Attempting to reactivate an active (non-suspended) account throws `InvalidOperationException`. | Student | Validation / Negative | **Passed** |
| **TC28** | `TC28_CategoryManagement_HappyPath_CreateAndRenameCategory` | Creates category and updates category name (`UpdateName`). Verifies DB persistence and string bounds. | System / Admin | Category Management | **Passed** |
| **TC29** | `TC29_CategoryManagement_Negative_RejectsEmptyOrExcessiveName` | Validates category name length (1 to 60 characters). Rejects empty, whitespace, and 61+ char names. | System | Data Validation | **Passed** |
| **TC30** | `TC30_EquipmentDetails_UpdateTitleAndDescriptionWithinLimits` | User A updates equipment title and description within valid limits (120 chars title, 2000 chars desc). | User A | Equipment Modification | **Passed** |
| **TC31** | `TC31_EquipmentDetails_Negative_RejectsExcessiveLengthOrEmptyTitle` | Rejects empty title, title > 120 chars, and description > 2000 chars via domain validation. | User A | Validation / Negative | **Passed** |
| **TC32** | `TC32_EquipmentAvailability_StatusTransitionAvailableToOnLoanAndBack` | Transitions equipment status from `Available` -> `OnLoan` -> `Available`. Verifies timestamp update. | System | State Transition | **Passed** |
| **TC33** | `TC33_EquipmentAvailability_Negative_CannotMarkAvailableWhenAlreadyAvailable` | Attempting to mark already `Available` equipment as available throws `InvalidOperationException`. | System | State Invariant | **Passed** |
| **TC34** | `TC34_EquipmentAvailability_Negative_CannotMarkOnLoanWhenAlreadyOnLoan` | Attempting to mark already `OnLoan` equipment as on loan throws `InvalidOperationException`. | System | State Invariant | **Passed** |
| **TC35** | `TC35_EquipmentRemoval_NormalRemovalByOwnerWhenAvailable` | Owner removes equipment when available. Soft deletion flags (`IsRemoved=1`, `RemovedByUserId`, reason) saved. | User A | Soft Deletion | **Passed** |
| **TC36** | `TC36_EquipmentRemoval_Negative_RejectsEmptyRemovalReasonOrInvalidActor` | Rejects soft deletion with empty reason, reason > 300 chars, or actor ID <= 0. | User A | Validation / Negative | **Passed** |
| **TC37** | `TC37_EquipmentRemoval_DatabaseCheckConstraintEnforcesRemovalMetadataIntegrity` | Direct SQL insert with `IsRemoved=1` but `RemovedByUserId=NULL` is rejected by check constraint `CK_EQUIPMENT_RemovalState`. | Database Check | DB Check Constraint | **Passed** |
| **TC38** | `TC38_EquipmentImages_ImagesPreserveDisplayOrderWhenRetrieved` | Equipment images inserted with varying display orders (2, 0, 1) are correctly sorted and retrieved. | User A | Media / Ordering | **Passed** |
| **TC39** | `TC39_EquipmentImages_Negative_RejectsEmptyUrlOrInvalidEquipmentId` | Rejects image creation with empty URL, equipmentId <= 0, or negative display order. | User A | Validation / Negative | **Passed** |
| **TC40** | `TC40_BorrowingDuration_Negative_RejectsNonPositiveRequestedOrApprovedDuration` | Rejects requested duration <= 0 or approved duration <= 0 via domain and DB check constraints. | User B | Validation / Negative | **Passed** |
| **TC41** | `TC41_BorrowingLifecycle_Negative_CannotCancelHandedOverOrReturnedRequest` | Attempting to cancel an already handed-over or returned borrowing request throws `InvalidOperationException`. | User B | Lifecycle Boundary | **Passed** |
| **TC42** | `TC42_BorrowingLifecycle_Negative_CannotMarkHandedOverUnlessApproved` | Attempting to transition a pending or rejected request to `HandedOver` throws `InvalidOperationException`. | System | Lifecycle Boundary | **Passed** |
| **TC43** | `TC43_BorrowingLifecycle_Negative_CannotMarkReturnedUnlessHandedOver` | Attempting to transition an approved (not yet handed over) request to `Returned` throws `InvalidOperationException`. | System | Lifecycle Boundary | **Passed** |
| **TC44** | `TC44_BorrowingFilteredIndex_AllowsMultiplePendingRequestsForSameEquipment` | Verifies filtered index allows multiple concurrent `Pending` requests from different users on the same item. | User B, User C | Concurrency | **Passed** |
| **TC45** | `TC45_BorrowingSequentialLoans_EquipmentCanBeReborrowedAfterPreviousReturn` | Verifies that after User B returns an item, User C can immediately borrow and be approved for it. | User B, User C | Multi-User Workflow | **Passed** |
| **TC46** | `TC46_HandoverConfirmation_OwnerCanConfirmFirstThenBorrower` | Verifies handover completion order invariance: Owner can confirm first, then Borrower confirms. | User A, User B | Workflow Invariance | **Passed** |
| **TC47** | `TC47_ReturnConfirmation_OwnerCanConfirmFirstThenBorrower` | Verifies return completion order invariance: Owner can confirm first, then Borrower confirms. | User A, User B | Workflow Invariance | **Passed** |
| **TC48** | `TC48_DisputeLifecycle_Negative_CannotOpenDisputeAfterReturnIsCompleted` | Attempting to open a dispute on a return that has already been mutually completed throws `InvalidOperationException`. | User A | Dispute Boundary | **Passed** |
| **TC49** | `TC49_DisputeLifecycle_Negative_CannotOpenDuplicateDisputeWhileOneIsOpen` | Attempting to open a second dispute while one is already in `Open` status throws `InvalidOperationException`. | User A | Dispute Boundary | **Passed** |
| **TC50** | `TC50_DisputeLifecycle_AdminResolvesDisputeAndPartiesConfirmReturnNormally` | Admin resolves dispute with resolution note; parties can then proceed with mutual confirmations to complete the return normally. | User A, User B, Admin | Dispute Resolution | **Passed** |

---

## 5. Test Execution Commands & Verification

### Running All Infrastructure Tests (Includes all 50 Business Rule Tests):
```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
dotnet test tests\Borrowly.Infrastructure.Tests\Borrowly.Infrastructure.Tests.csproj --logger "console;verbosity=normal"
```

### Running All Domain Tests:
```powershell
dotnet test tests\Borrowly.Domain.Tests\Borrowly.Domain.Tests.csproj
```

### Running Complete Solution Suite:
```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
dotnet test Borrowly.slnx
```

---

## 6. Verification Summary Matrix

| Category | Suite | Implemented Tests | Passed | Failed | Status |
|---|---|---|---|---|---|
| Domain Business Rules | `Borrowly.Domain.Tests` | 132 | 132 | 0 | **PASSED** |
| Database Constraints & Mappings | `Borrowly.Infrastructure.Tests` | 17 | 17 | 0 | **PASSED** |
| End-to-End User Scenario Tests | `Borrowly.Infrastructure.Tests` | 50 | 50 | 0 | **PASSED** |
| **Total Test Suite** | **All Projects** | **199** | **199** | **0** | **100% SUCCESS** |
