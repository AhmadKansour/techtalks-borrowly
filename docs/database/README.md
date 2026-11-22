
# Borrowly — Database Documentation

**Author:** Mohamed Hammoud  
**Last Updated:** 2026-11-22  
**Status:** Implemented — Verification Pending

## 1. Overview

Borrowly uses Microsoft SQL Server with Entity Framework Core 10 to manage application data.

The database schema is defined and maintained through EF Core migrations. Entity configurations are maintained in the Infrastructure project.

| Component | Technology |
| --- | --- |
| Database | BorrowlyDb |
| Database Engine | Microsoft SQL Server |
| Local Database Options | SQL Server Express or SQL Server 2022 via Docker |
| Backend | ASP.NET Core / .NET 10 |
| ORM | Entity Framework Core 10 |
| Database Authentication | Windows Authentication (local SQL Express) or SQL Server Authentication (Docker) |
| Schema Management | EF Core Migrations |

## 2. Documentation Structure

| File | Description |
| --- | --- |
| `DATABASE_DESIGN.md` | Database design, entities, columns, relationships, constraints, indexes, and design decisions |
| `DATABASE_SETUP.md` | Local SQL Server setup, connection configuration, migrations, and API startup |
| `DATABASE_TESTING.md` | Database testing strategy, test cases, and execution history |
| `ER_MODEL.png` | Entity Relationship Model |

## 3. Database Schema

The database contains seven core tables:

1. `USER`
2. `CATEGORY`
3. `EQUIPMENT`
4. `EQUIPMENT_IMAGE`
5. `BORROWING_REQUEST`
6. `HANDOVER_RECORD`
7. `RETURN_RECORD`

The schema supports user accounts, equipment listings, categories, borrowing workflows, handover records, and return records.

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
            └── BorrowlyDbContextModelSnapshot.cs
```

Main components:

- **BorrowlyDbContext:** Defines database access and DbSets.
- **Entity Configurations:** Define table mappings, relationships, indexes, and constraints.
- **Migrations:** Track and apply database schema changes.
- **Model Snapshot:** Stores the current EF Core model representation.

## 5. Database Features

The implementation includes:

- Seven core database tables.
- Primary and foreign keys.
- Unique constraints and indexes.
- Check constraints.
- Explicit foreign-key delete behaviors.
- Equipment soft deletion.
- SQL Server RowVersion concurrency handling.
- Entity validation and persistence.
- Database migration support.

Some business rules, database constraints, and integration behavior remain under review and require testing before the implementation is considered fully verified.

## 6. Local Development Setup

### Prerequisites

For local SQL Server Express development, install and configure:

- .NET 10 SDK.
- SQL Server Express or another compatible SQL Server instance.
- `sqlcmd`.
- Repository-local .NET tools.

Verify the SDK:

```powershell
dotnet --version
```

Verify SQL Server Express:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT @@VERSION;"
```

### Connection String

Configure `DefaultConnection` in the API configuration.

For local development, the connection string can be configured in:

```text
backend/Borrowly.Api/appsettings.Development.json
```

Example local development configuration:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BorrowlyDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

Use your local SQL Server instance name if it differs.

Do not commit passwords, production credentials, or other sensitive connection strings.

### Docker-Based Development

Borrowly also provides a Docker Compose environment.

Docker is an alternative to installing SQL Server Express locally.

Prerequisites:

- Docker Desktop with Docker Compose.
- A running Docker engine.
- A local `.env` file containing the required SQL Server password.

From the repository root:

1. Copy `.env.example` to `.env`.
2. Replace `REPLACE_WITH_STRONG_LOCAL_PASSWORD` with a strong local password.
3. Ensure Docker Desktop is running.
4. Start the services:

```powershell
docker compose up --build -d
```

The Compose configuration defines the following services:

| Service | Purpose |
| --- | --- |
| `db` | SQL Server 2022 database |
| `migrate` | Applies EF Core migrations |
| `backend` | ASP.NET Core Web API |
| `frontend` | React/Vite development server |
| `tests` | Optional infrastructure test service |

Check container status:

```powershell
docker compose ps
```

Inspect migration logs:

```powershell
docker compose logs migrate
```

Inspect backend logs:

```powershell
docker compose logs backend
```

The configured development ports are:

| Service | Port |
| --- | --- |
| SQL Server | 1433 |
| Backend API | 8080 |
| React frontend | 5173 |

**Important:** Docker startup, SQL Server health checks, and migration execution must be tested before this environment is considered verified.

## 7. Restore and Build

Run commands from the repository root.

Restore local tools:

```powershell
dotnet tool restore
```

Verify EF Core CLI:

```powershell
dotnet ef --version
```

Restore the API:

```powershell
dotnet restore .\backend\Borrowly.Api\Borrowly.Api.csproj
```

Build the solution:

```powershell
dotnet build .\Borrowly.slnx
```

## 8. Database Migrations

EF Core migrations are the source of truth for the database schema.

### Apply migrations

For local development with a configured SQL Server connection:

```powershell
dotnet ef database update --project .\backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project .\backend\Borrowly.Api\Borrowly.Api.csproj
```

This creates `BorrowlyDb` if it does not exist and applies pending migrations, provided the configured SQL Server account has sufficient permissions.

For Docker development, the `migrate` service is configured to apply migrations automatically.

### Create a new migration

After making and reviewing database model changes:

```powershell
dotnet ef migrations add MigrationName --project .\backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project .\backend\Borrowly.Api\Borrowly.Api.csproj --output-dir Persistence\Migrations
```

Replace `MigrationName` with a meaningful name describing the change.

Review the generated migration before applying it.

### Migration rules

- Do not manually maintain a competing database schema.
- Do not edit migration history manually to hide errors.
- Keep migrations and model configurations synchronized.
- Review schema changes before applying them to shared environments.
- Verify that migrations succeed before merging database changes.

## 9. Verify the Database

The following commands use local SQL Server Express with Windows Authentication.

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

When using Docker, connect to the SQL Server instance configured by Docker Compose instead of the local SQL Express instance.

## 10. Database Integration Tests

Test project:

```text
tests/Borrowly.Infrastructure.Tests/
```

The project uses xUnit, EF Core, and SQL Server.

Implemented test code covers:

- Database connection and migration verification.
- Entity insertion and retrieval.
- Foreign-key relationships.
- Unique constraints.
- Check constraints.
- RowVersion concurrency.
- Equipment soft deletion.

These tests must be executed successfully before their results can be considered verified.

Additional testing is needed for critical business scenarios, including prevention of overlapping active borrowing requests.

### Test Database Safety

Integration tests use a unique temporary SQL Server database rather than the development database.

Configure the test connection for local SQL Server Express:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
```

The test fixture creates a uniquely named database and attempts to clean it up after testing.

**Important:** Never configure the test connection to use `BorrowlyDb` or a shared production database.

### Run Infrastructure Integration Tests

```powershell
dotnet test .\tests\Borrowly.Infrastructure.Tests\Borrowly.Infrastructure.Tests.csproj --logger "console;verbosity=normal"
```

### Run All Solution Tests

From the repository root:

```powershell
dotnet test .\Borrowly.slnx
```

This includes both Domain and Infrastructure test projects.

Infrastructure tests require a reachable SQL Server instance and the configured test connection string.

### Run Tests Through Docker

The Docker Compose configuration also includes an optional infrastructure test service.

Run it using:

```powershell
docker compose --profile test run --rm tests
```

Review the output to confirm successful execution.

## 11. Run the API

Start the API locally:

```powershell
dotnet run --project .\backend\Borrowly.Api\Borrowly.Api.csproj --no-launch-profile --urls http://localhost:5050
```

If the database health endpoint is configured, verify connectivity:

```powershell
curl.exe -i http://localhost:5050/api/database-health
```

Expected successful response:

```json
{
  "status": "Connected",
  "database": "BorrowlyDb"
}
```

The response above is an expected example, not a confirmed test result.

For Docker development, the configured backend port is `8080`.

## 12. Database Safety

- Never run destructive database commands without confirming the target database.
- Never drop or reset shared, staging, or production databases.
- Keep development and integration-test databases isolated.
- Use EF Core migrations for schema changes.
- Back up important data before performing maintenance.
- Never commit real passwords or credentials to GitHub.

### Database Setup Automation

A Windows batch script is provided to automate the local database setup.

**Script location:**

`scripts/database/setup-database.bat`

Run it from the repository root or by double-clicking the file.

The script is designed to:

1. Restore local .NET tools.
2. Restore solution dependencies.
3. Build the solution.
4. Apply EF Core migrations.
5. Verify that `BorrowlyDb` exists.

**Requirements:**

- .NET 10 SDK.
- SQL Server Express running as `.\SQLEXPRESS`.
- Windows Authentication access to SQL Server.
- `sqlcmd` available in PATH.

The script does not intentionally drop or reset the database.

Verify that the script's SQL Server instance matches the instance configured for EF Core migrations before running it.

## 13. Current Implementation Status

| Component | Status |
| --- | --- |
| Domain entities | Implemented; business rules under review |
| BorrowlyDbContext | Implemented |
| Entity configurations | Implemented; constraints under review |
| Initial migration | Created; execution verification pending |
| SQL Server database | Configured; deployment verification pending |
| Database relationships | Implemented |
| Constraints and indexes | Implemented; double-booking verification pending |
| RowVersion concurrency | Configured; integration verification pending |
| Equipment soft deletion | Implemented; removal rules under review |
| Integration test project | Implemented; execution verification pending |
| Docker Compose environment | Configured; startup verification pending |
| Database documentation | Under review |

---

**Borrowly Database Documentation — End**

