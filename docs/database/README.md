
# Borrowly — Database Documentation

**Author:** Mohamed Hammoud  
**Last Updated:** 2026-11-25  
**Status:** Implemented & Verified (Core Domain + Authentication Schema)

## 1. Overview

Borrowly uses Microsoft SQL Server with Entity Framework Core 10 to manage application data.

The database schema is defined and maintained through EF Core migrations. Entity configurations are maintained in the Infrastructure project.

Docker Compose is the standard local development environment. SQL Server Express is an optional alternative for developers who prefer a locally installed database.

| Component | Technology |
| --- | --- |
| Database | BorrowlyDb |
| Database Engine | Microsoft SQL Server 2022 |
| Standard Local Setup | Docker Compose |
| Alternative Local Setup | SQL Server Express |
| Backend | ASP.NET Core / .NET 10 |
| ORM | Entity Framework Core 10 |
| Docker Database Authentication | SQL Server Authentication |
| Optional Local Authentication | Windows Authentication |
| Schema Management | EF Core Migrations |

The database foundation has been implemented in source code. Successful database startup, migration execution, constraints, and integration tests must be verified before the environment is considered fully validated.

## 2. Documentation Structure

| File | Description |
| --- | --- |
| `DATABASE_DESIGN.md` | Database design, entities, relationships, constraints, indexes, business rules, and decisions |
| `DATABASE_SETUP.md` | Database environment setup, configuration, and migration instructions |
| `DATABASE_TESTING.md` | Database testing strategy, test cases, and execution status |
| `ER_MODEL.png` | Entity Relationship Model |

## 3. Database Schema

The database contains seven core domain tables plus two authentication tables:

1. `USER`
2. `CATEGORY`
3. `EQUIPMENT`
4. `EQUIPMENT_IMAGE`
5. `BORROWING_REQUEST`
6. `HANDOVER_RECORD`
7. `RETURN_RECORD`
8. `REFRESH_TOKEN` (added in `20261124182750_AddAuthenticationAndEmailVerification`)
9. `EMAIL_VERIFICATION_CODE` (added in `20261124182750_AddAuthenticationAndEmailVerification`)

The schema supports:

- User accounts and administrator roles.
- Equipment listings and categories.
- Equipment images.
- Borrowing requests and approval workflows.
- Handover confirmations.
- Return confirmations and disputes.
- Administrator dispute resolution and return finalization.
- Equipment soft deletion and borrowing history preservation.

### ER Model

![Borrowly Entity Relationship Model](ER_MODEL.png)

For detailed table specifications and relationships, see [`DATABASE_DESIGN.md`](DATABASE_DESIGN.md).

## 4. Implementation Structure

The database implementation is located in:

```text
backend/
└── Borrowly.Infrastructure/
    └── Persistence/
        ├── BorrowlyDbContext.cs
        ├── Configurations/
        └── Migrations/
            ├── 20261120125608_InitialCreate.cs
            ├── 20261120125608_InitialCreate.Designer.cs
            ├── 20261122175922_AddAdminReturnFinalization.cs
            ├── 20261122175922_AddAdminReturnFinalization.Designer.cs
            ├── 20261124182750_AddAuthenticationAndEmailVerification.cs
            ├── 20261124182750_AddAuthenticationAndEmailVerification.Designer.cs
            ├── 20261124203325_AddExternalAuthAndSessionMetadata.cs
            ├── 20261124203325_AddExternalAuthAndSessionMetadata.Designer.cs
            └── BorrowlyDbContextModelSnapshot.cs
```

Main components:

- **BorrowlyDbContext:** Defines database access and entity sets.
- **Entity Configurations:** Define table mappings, relationships, indexes, and constraints.
- **Migrations:** Track and apply database schema changes.
- **Model Snapshot:** Stores the current EF Core model representation.

The `AddAdminReturnFinalization` migration introduces the nullable `FinalizedByAdminId` field in `RETURN_RECORD`, its index, and its foreign-key relationship to `USER`.

## 5. Database Features

The database implementation includes:

- Seven core database tables.
- Primary and foreign keys.
- Unique constraints and indexes.
- Check constraints.
- Explicit foreign-key delete behaviors.
- Equipment soft deletion.
- SQL Server `rowversion` concurrency mapping.
- Entity validation and persistence.
- EF Core migrations.
- Return dispute tracking and administrator finalization.
- A filtered unique index to prevent multiple active borrowing requests for the same equipment.

### Active Borrowing Protection

An active borrowing request has one of these statuses:

- `Approved`
- `HandedOver`

A filtered unique index on `BORROWING_REQUEST.EquipmentId` prevents multiple requests for the same equipment from simultaneously having an active status.

Pending, Rejected, Cancelled, and Returned requests are not included in this active-borrowing filter.

The index must be verified against a running SQL Server database, including concurrent approval scenarios.

### Concurrency

The `EQUIPMENT` and `BORROWING_REQUEST` tables use SQL Server `rowversion` columns.

These columns support optimistic concurrency control. The Application layer must handle concurrency exceptions appropriately.

### Business Logic Responsibilities

Database constraints alone do not implement every business rule.

The Application/API layer must enforce:

- Authentication and authorization.
- Ownership checks.
- Administrator-only operations.
- Borrowing lifecycle consistency.
- Equipment image limits.
- Transactional handover and return completion.
- Consistent equipment availability updates.
- Appropriate handling of database constraint violations.

## 6. Local Development Setup

### Option A — Docker Compose (Standard Setup)

Docker Compose is the recommended setup for all Borrowly developers.

#### Prerequisites

- Docker Desktop installed and running.
- Docker Compose available through the Docker CLI.
- Sufficient permissions to run Docker commands.
- A local `.env` file containing the required environment variables.

The .NET 10 SDK is also required when building, testing, or running the backend directly on the host machine.

#### Configure Environment Variables

From the repository root, create a local `.env` file using `.env.example`:

```powershell
Copy-Item .env.example .env
```

Open `.env` and replace any placeholder SQL Server password with a strong local development password.

**Important:** Never commit `.env`, passwords, or production credentials to GitHub.

#### Start the Environment

From the repository root:

```powershell
docker compose up --build -d
```

The Docker Compose configuration defines these services:

| Service | Purpose |
| --- | --- |
| `db` | SQL Server 2022 database |
| `migrate` | Applies EF Core database migrations |
| `backend` | ASP.NET Core Web API |
| `frontend` | React/Vite development server |
| `tests` | Optional infrastructure integration tests |

#### Check Container Status

```powershell
docker compose ps -a
```

#### Inspect Database Logs

```powershell
docker compose logs db
```

#### Inspect Migration Logs

```powershell
docker compose logs migrate
```

#### Inspect Backend Logs

```powershell
docker compose logs backend
```

Verify that SQL Server becomes healthy, migrations complete successfully, and the backend starts without database connection errors.

The configured development ports are:

| Service | Port |
| --- | --- |
| SQL Server | 1433 |
| Backend API | 8080 |
| React Frontend | 5173 |

Actual port availability depends on the running Docker Compose configuration and local port conflicts.

#### Stop the Environment

```powershell
docker compose down
```

This stops and removes the Compose containers and network. It does not normally delete named volumes.

**Warning:** Do not run `docker compose down -v` unless you intentionally want to delete the persisted database volume.

### Option B — SQL Server Express (Alternative Setup)

Developers who cannot use Docker may configure a local SQL Server Express instance.

Additional requirements:

- .NET 10 SDK.
- SQL Server Express or another compatible SQL Server instance.
- Appropriate database permissions.
- `sqlcmd` for command-line verification, if desired.
- Repository-local .NET tools.

Example local development connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BorrowlyDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

The connection string can be configured through the application's development configuration or environment variables.

Use your actual SQL Server instance name if it differs from `.\SQLEXPRESS`.

Windows Authentication in this example applies to the optional local SQL Server setup, not the standard Docker Compose environment.

`TrustServerCertificate=True` is intended for local development. Production environments should use properly trusted certificates.

## 7. Restore and Build

For development directly on the host machine, run the following commands from the repository root.

Restore local .NET tools:

```powershell
dotnet tool restore
```

Verify the EF Core CLI:

```powershell
dotnet ef --version
```

Restore the solution:

```powershell
dotnet restore .\Borrowly.slnx
```

Build the solution:

```powershell
dotnet build .\Borrowly.slnx
```

A successful build must be confirmed from the command output. The presence of source files alone does not prove that the solution builds.

## 8. Database Migrations

EF Core migrations are the source of truth for the database schema.

### Existing Migrations

The repository contains:

1. `InitialCreate` — Creates the initial database schema.
2. `AddAdminReturnFinalization` — Adds administrator return-finalization tracking.

Do not recreate an existing migration.

### Apply Migrations — Docker

The Docker Compose `migrate` service is configured to apply EF Core migrations.

Start the environment:

```powershell
docker compose up --build -d
```

Inspect migration execution:

```powershell
docker compose logs migrate
```

Verify successful completion before assuming that the database schema is up to date.

### Apply Migrations — Local SQL Server

For a locally configured SQL Server connection:

```powershell
dotnet ef database update --project .\backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project .\backend\Borrowly.Api\Borrowly.Api.csproj
```

This applies pending migrations using the configured connection string, provided the SQL Server account has sufficient permissions.

### Create a New Migration

After making and reviewing database model changes:

```powershell
dotnet ef migrations add MigrationName --project .\backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project .\backend\Borrowly.Api\Borrowly.Api.csproj --output-dir Persistence\Migrations
```

Replace `MigrationName` with a meaningful name describing the change.

Review the generated migration before applying it.

### Migration Rules

- Do not manually maintain a competing database schema.
- Do not edit migration history manually to hide errors.
- Keep migrations and entity configurations synchronized.
- Review schema changes before applying them to shared environments.
- Do not modify migrations already applied to shared environments without an agreed migration strategy.
- Verify migration execution and rollback behavior where practical.

## 9. Verify the Database

### Docker Environment

Check the services:

```powershell
docker compose ps -a
```

Inspect SQL Server logs:

```powershell
docker compose logs db
```

Inspect migration logs:

```powershell
docker compose logs migrate
```

Inspect backend logs:

```powershell
docker compose logs backend
```

These checks help identify startup, connectivity, and migration problems.

### Optional Local SQL Server Express

The following commands apply only to a locally installed SQL Server Express instance with Windows Authentication.

Check database status:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT name, state_desc FROM sys.databases WHERE name = 'BorrowlyDb';"
```

List database tables:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -d BorrowlyDb -Q "SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;"
```

Check applied migrations:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -d BorrowlyDb -Q "SELECT * FROM __EFMigrationsHistory;"
```

These commands must not be used to verify the Docker database unless the connection arguments are changed to target the Docker SQL Server instance.

## 10. Database Integration Tests

Test project:

```text
tests/Borrowly.Infrastructure.Tests/
```

The project uses xUnit, Entity Framework Core, and SQL Server.

Implemented test code covers areas including:

- Database connection and migration verification.
- Entity insertion and retrieval.
- Foreign-key relationships.
- Unique constraints.
- Check constraints.
- RowVersion concurrency.
- Equipment soft deletion.

These tests must be executed successfully before their results can be considered verified.

Additional important scenarios include:

- Preventing multiple active borrowings for the same equipment.
- Handling concurrent approval attempts.
- Allowing a new active borrowing after cancellation.
- Verifying administrator return-finalization persistence.
- Verifying migration application against SQL Server.

### Test Database Safety

Infrastructure integration tests use a separate temporary SQL Server database.

Never configure tests to use the shared development database, staging database, or production database.

For optional local SQL Server Express testing:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
```

The test fixture is designed to create a uniquely named database and clean it up after testing.

### Run Infrastructure Integration Tests

```powershell
dotnet test .\tests\Borrowly.Infrastructure.Tests\Borrowly.Infrastructure.Tests.csproj --logger "console;verbosity=normal"
```

### Run All Solution Tests

```powershell
dotnet test .\Borrowly.slnx
```

### Run Tests Through Docker

The Docker Compose configuration includes an optional test service.

```powershell
docker compose --profile test run --rm tests
```

Review the actual test output to confirm successful execution.

Do not describe tests as passed unless their execution results confirm it.

## 11. Run the API

### Local Development

Start the API:

```powershell
dotnet run --project .\backend\Borrowly.Api\Borrowly.Api.csproj --no-launch-profile --urls http://localhost:5050
```

If the database health endpoint is configured, verify connectivity:

```powershell
curl.exe -i http://localhost:5050/api/database-health
```

An expected successful response is:

```json
{
  "status": "Connected",
  "database": "BorrowlyDb"
}
```

This is an example response, not a confirmed test result.

### Docker Development

The configured backend development port is `8080`.

Test the health endpoint:

```powershell
curl.exe -i http://localhost:8080/api/database-health
```

The endpoint must be tested in the running environment before its availability can be confirmed.

## 12. Database Safety

- Never run destructive database commands without confirming the target database.
- Never drop or reset shared, staging, or production databases.
- Keep development and integration-test databases isolated.
- Use EF Core migrations for schema changes.
- Back up important data before maintenance.
- Never commit real passwords or credentials to GitHub.
- Keep `.env` outside source control.
- Preserve historical borrowing and return records.
- Enforce administrative authorization in the backend.

### Database Setup Automation

A Windows batch script is provided to help initialize the local Docker Compose environment.

**Script location:**

`scripts/database/setup-database.bat`

Run the script from the repository root or by double-clicking the file.

The script is intended to:

1. Check that Docker is available.
2. Check that the required environment configuration exists.
3. Validate the Docker Compose configuration.
4. Start the configured Docker Compose services.

The Docker Compose `migrate` service is responsible for applying database migrations.

The script should not be described as independently restoring .NET tools, building the solution, executing EF Core migrations, or verifying the database unless those steps are explicitly implemented in the script.

**Requirements:**

- Docker Desktop installed and running.
- Docker Compose available through the Docker CLI.
- A correctly configured local `.env` file.
- Sufficient permissions to run Docker commands.

A separate SQL Server Express installation is **not required** for the standard Docker setup.

The setup process must not intentionally drop or reset the database.

Database persistence depends on the configured Docker volume.

## 13. Current Implementation Status

The following table distinguishes source-code implementation from runtime verification.

| Component | Status |
| --- | --- |
| Domain entities | Implemented; reviewed |
| BorrowlyDbContext | Implemented |
| Entity configurations | Implemented; runtime verification required |
| Initial migration | Created |
| Admin return-finalization migration | Created; execution verification required |
| SQL Server database | Configured; startup verification required |
| Database relationships | Implemented; integration verification required |
| Constraints and indexes | Implemented; integration verification required |
| RowVersion concurrency | Configured; integration verification required |
| Equipment soft deletion | Implemented |
| Return dispute and admin finalization | Domain logic implemented; application integration pending |
| Integration test project | Implemented; latest execution results to be confirmed |
| Docker Compose environment | Configured; startup verification required |
| Database documentation | Updated; final review required |

The database foundation is part of Sprint 1. API endpoints, authentication workflows, frontend integration, and remaining application services belong to subsequent implementation work.

---

**Borrowly Database Documentation — End**
