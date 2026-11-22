
# Borrowly — Database Testing

**Last Updated:** 2026-11-22  
**Status:** Test implementation documented — final verification pending

## 1. Purpose

This document records the database testing strategy, test implementation, execution history, and verification status for Borrowly.

Database tests help verify that the Entity Framework Core model, SQL Server constraints, migrations, and persistence behavior match the approved database design.

Test implementation and successful test execution are tracked separately.

## 2. Test Environment

- Framework: .NET 10
- Test Framework: xUnit
- ORM: Entity Framework Core 10
- Database Provider: Microsoft SQL Server
- Test Database: Unique temporary SQL Server database per test fixture
- Development Database: `BorrowlyDb` (must remain untouched)
- Test Project: `tests/Borrowly.Infrastructure.Tests`

Infrastructure tests require a running SQL Server instance and an appropriate test connection string.

## 3. Test Project Structure

`tests/Borrowly.Infrastructure.Tests`

| Folder | Responsibility |
| --- | --- |
| `Configurations` | EF Core model configuration tests, where implemented |
| `Constraints` | Database constraint and index tests |
| `Fixtures` | Shared database setup and cleanup |
| `Persistence` | Entity persistence, migration, and concurrency tests |
| `Relationships` | Foreign-key and relationship tests |
| `TestData` | Reusable test data, where implemented |

The repository also contains:

`tests/Borrowly.Domain.Tests`

Domain tests verify entity behavior and business rules independently of database integration tests.

## 4. Test Cases and Progress

The following statuses distinguish test code reviewed in PR #3 from successful execution.

| ID | Test Case | Implementation Status | Execution Status |
| --- | --- | --- | --- |
| DB-001 | Create and retrieve valid related entities | Implemented | Final verification pending |
| DB-002 | Verify foreign-key relationships | Implemented | Reported passed |
| DB-003 | Verify unique indexes | Implemented; coverage review pending | Final verification pending |
| DB-004 | Verify check constraints | Implemented; coverage review pending | Final verification pending |
| DB-005 | Verify one-to-one relationships | Implemented | Final verification pending |
| DB-006 | Verify RowVersion concurrency | Implemented | Reported passed |
| DB-007 | Verify soft deletion persistence | Implemented | Reported passed |
| DB-008 | Prevent overlapping active borrowing requests | Additional coverage required | Not verified |
| DB-009 | Verify removed equipment is excluded from normal listings | Additional coverage required | Not verified |

**Note:** "Reported passed" refers to the existing execution log. These results must be confirmed against current test output before final PR approval.

## 5. Test Database Safety

Infrastructure tests use a temporary database with a unique name.

The test fixture is designed to:

1. Read the test SQL Server connection string.
2. Create a uniquely named test database.
3. Apply EF Core migrations.
4. Execute database tests.
5. Clean up the temporary database.

The test database must be isolated from development, staging, and production data.

Never configure tests to delete or reset `BorrowlyDb` or another shared database.

Review the test fixture's safety checks before running tests against a shared SQL Server instance.

## 6. Running Tests

Run commands from the repository root.

### 6.1 Configure SQL Server

For a local SQL Server Express instance using Windows Authentication:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
```

Replace the instance name if necessary.

### 6.2 Run Infrastructure Tests

```powershell
dotnet test tests\Borrowly.Infrastructure.Tests\Borrowly.Infrastructure.Tests.csproj --logger "console;verbosity=normal"
```

### 6.3 Run Domain Tests

```powershell
dotnet test tests\Borrowly.Domain.Tests\Borrowly.Domain.Tests.csproj --logger "console;verbosity=normal"
```

### 6.4 Run All Solution Tests

```powershell
dotnet test Borrowly.slnx
```

The root solution includes both Domain and Infrastructure test projects.

### 6.5 Run Infrastructure Tests Through Docker

The Docker Compose configuration includes an optional infrastructure test service.

```powershell
docker compose --profile test run --rm tests
```

Docker test execution must be verified before it is considered supported and passing.

## 7. Execution Log

### 2026-11-20 — Initial Test Setup

The original development log recorded:

- Created `Borrowly.Infrastructure.Tests`.
- Added the Infrastructure project reference.
- Added the test project to the root solution.
- Verified the solution builds successfully.
- Verified the initial xUnit test passes.
- Confirmed the local SQL Server connection configuration.
- No database integration tests implemented at this initial stage.

### 2026-11-20 — Test Infrastructure Preparation

The original development log recorded:

- Created the infrastructure test folder structure.
- Reviewed User, Category, Equipment, EquipmentImage, and BorrowlyDbContext.
- Designed a SQL Server fixture using a unique temporary database.
- Added a safety check intended to prevent use of the development database.
- Planned real EF Core migrations during test initialization.

**Status at that stage:** Test fixture implemented; build verification pending.

### Database Migration Test

**Previously reported result:** 1 passed, 0 failed.

Reported checks:

- SQL Server connection succeeded.
- EF Core migrations applied.
- No pending migrations remained.
- Temporary test database was cleaned up.

Current branch execution still requires verification.

### Relationship Tests

**Previously reported result:** 3 passed, 0 failed.

Reported checks:

- Equipment deletion restricted when related images exist.
- Category deletion restricted when related equipment exists.
- User deletion restricted when related equipment exists.

Current branch execution still requires verification.

### RowVersion Concurrency Tests

**Previously reported result:** 2 passed, 0 failed.

Reported checks:

- First concurrent update succeeded.
- Update using a stale RowVersion failed.
- EF Core raised `DbUpdateConcurrencyException`.

Current branch execution still requires verification.

### Soft Delete Test

**Previously reported result:** 1 passed, 0 failed.

Reported checks:

- Equipment remained in the database after removal.
- Removal metadata was persisted.

Persistence of removal metadata does not, by itself, prove that removed equipment is excluded from normal listing queries.

Current branch execution still requires verification.

## 8. Outstanding Verification

Before approving the database PR, verify:

- The root solution builds successfully.
- Domain tests pass.
- Infrastructure tests pass against an isolated SQL Server database.
- The initial migration applies successfully.
- Foreign-key, unique-index, and check constraints behave as expected.
- RowVersion concurrency prevents stale updates.
- Active borrowing requests cannot double-book equipment.
- Equipment soft deletion preserves records while excluding removed listings from normal queries.
- Test database cleanup does not affect development or shared databases.

If a test fails, record its name, error message, and reproduction steps.

## 9. Final Test Results

| Verification | Result |
| --- | --- |
| Root solution build | Pending current verification |
| Domain test suite | Pending current verification |
| Infrastructure test suite | Pending current verification |
| Docker-based integration tests | Pending current verification |
| Migration execution | Pending current verification |
| Double-booking prevention | Pending additional verification |
| Test database isolation | Pending final safety verification |

Update this table only after executing the relevant commands and reviewing the results.

---

**Borrowly Database Testing — End**
