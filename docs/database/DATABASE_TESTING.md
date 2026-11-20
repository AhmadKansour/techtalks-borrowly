# Database Testing

## 1. Purpose

This document records the database testing strategy, implementation steps, test cases, and results for Borrowly.

## 2. Test Environment

- Framework: .NET 10
- Test Framework: xUnit
- ORM: Entity Framework Core 10
- Database Provider: SQL Server
- Test Database: Unique temporary SQL Server database per test fixture.
- Development Database: `BorrowlyDb` (must remain untouched)

## 3. Test Project Structure

`tests/Borrowly.Infrastructure.Tests`

- `Configurations`: EF Core model configuration tests.
- `Constraints`: Database constraint and index tests.
- `Fixtures`: Shared database test setup and cleanup.
- `Persistence`: Data insertion, retrieval, and update tests.
- `Relationships`: Foreign key and relationship tests.
- `TestData`: Reusable valid test data.

## 4. Test Cases and Progress

| ID     | Test Case                                  | Status  |
| ------ | ------------------------------------------ | ------- |
| DB-001 | Create and retrieve valid related entities | Planned |
| DB-002 | Verify foreign key relationships           | Planned |
| DB-003 | Verify unique indexes                      | Planned |
| DB-004 | Verify check constraints                   | Planned |
| DB-005 | Verify one-to-one relationships            | Planned |
| DB-006 | Verify RowVersion concurrency              | Planned |
| DB-007 | Verify soft deletion behavior              | Planned |

## 5. Execution Log

### 2026-11-20

- Created `Borrowly.Infrastructure.Tests`.
- Added the Infrastructure project reference.
- Added the test project to the root solution.
- Verified the solution builds successfully.
- Verified the initial xUnit test passes.
- Confirmed the local SQL Server connection configuration.
- No database integration tests implemented yet.

### 2026-11-20 — Test Infrastructure Preparation

- Created the `Borrowly.Infrastructure.Tests` folder structure.
- Reviewed User, Category, Equipment, EquipmentImage, and BorrowlyDbContext.
- Designed a SQL Server fixture using a unique temporary database per test session.
- Added a safety check to prevent connecting directly to the development database.
- Planned to apply real EF Core migrations during test initialization.

**Status:** Test database fixture implemented; build verification pending.

### Database Migration Test

- Status: Passed
- Verified SQL Server connection.
- Verified migrations are applied successfully.
- Confirmed no pending migrations.
- Test database uses a unique temporary name and is cleaned up after the test.
- Result: 1 passed, 0 failed.


### Relationship Tests

- Status: Passed
- Verified that equipment cannot be deleted while images exist.
- Verified that categories cannot be deleted while equipment exists.
- Verified that users cannot be deleted while they own equipment.
- Result: 3 passed, 0 failed.

### RowVersion Concurrency Test

- Status: Passed
- Verified that the first concurrent update succeeds.
- Verified that a second update using a stale RowVersion is rejected.
- Confirmed that EF Core throws DbUpdateConcurrencyException.
- Result: 2 passed, 0 failed.

### Soft Delete Test

- Status: Passed
- Verified that equipment remains in the database after removal.
- Verified IsRemoved, RemovedByUserId, RemovedAt, and RemovalReason.
- Result: 1 passed, 0 failed.