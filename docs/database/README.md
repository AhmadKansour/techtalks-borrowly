# Borrowly — Database Documentation

**Author:** Mohamed Hammoud  
**Last Updated:** 2026-11-20  
**Status:** Implemented

## 1. Overview

Borrowly uses Microsoft SQL Server with Entity Framework Core 10 to manage application data.

The database schema is defined and maintained through EF Core migrations. Entity configurations are maintained in the Infrastructure project.

| Component         | Technology               |
| ----------------- | ------------------------ |
| Database          | BorrowlyDb               |
| Database Engine   | Microsoft SQL Server     |
| Local Instance    | SQL Server Express       |
| Backend           | ASP.NET Core / .NET 10   |
| ORM               | Entity Framework Core 10 |
| Authentication    | Windows Authentication   |
| Schema Management | EF Core Migrations       |

## 2. Documentation Structure

| File                  | Description                                                                                            |
| --------------------- | ------------------------------------------------------------------------------------------------------ |
| `DATABASE_DESIGN.md`  | Complete database design, entities, columns, relationships, constraints, indexes, and design decisions |
| `DATABASE_SETUP.md`   | Local SQL Server setup, connection configuration, migrations, and API startup                          |
| `DATABASE_TESTING.md` | Database testing strategy, test cases, and execution history                                           |
| `ER_MODEL.png`        | Entity Relationship Model                                                                              |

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

## 6. Local Development Setup

### Prerequisites

Install and configure:

- .NET 10 SDK.
- SQL Server Express or another compatible SQL Server instance.
- `sqlcmd`.
- Repository-local .NET tools.

Verify the SDK:

```powershell
dotnet --version
```

Verify SQL Server:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT @@VERSION;"
```

### Connection String

Configure `DefaultConnection` in:

```text
backend/Borrowly.Api/appsettings.json
```

Example local development connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BorrowlyDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

Use your local SQL Server instance name if it differs.

Do not commit production credentials or sensitive connection strings.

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

```powershell
dotnet ef database update --project .\backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project .\backend\Borrowly.Api\Borrowly.Api.csproj
```

This creates `BorrowlyDb` if it does not exist and applies pending migrations, provided the SQL Server account has sufficient permissions.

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

## 9. Verify the Database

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

## 10. Database Integration Tests

Test project:

```text
tests/Borrowly.Infrastructure.Tests/
```

The project uses xUnit, EF Core, and SQL Server.

Implemented test coverage includes:

- Database connection and migration verification.
- Entity insertion and retrieval.
- Foreign-key relationships.
- Unique constraints.
- Check constraints.
- RowVersion concurrency.
- Equipment soft deletion.

### Test database safety

Integration tests use a unique temporary SQL Server database rather than the development database.

Configure the test connection:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
```

The test fixture creates a uniquely named database and cleans it up after the fixture finishes.

**Important:** Never configure the test connection to use `BorrowlyDb` or a shared production database.

### Run all database tests

```powershell
dotnet test .\tests\Borrowly.Infrastructure.Tests\Borrowly.Infrastructure.Tests.csproj --logger "console;verbosity=normal"
```

## 11. Run the API

Start the API:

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

## 12. Database Safety

- Never run destructive database commands without confirming the target database.
- Never drop or reset shared, staging, or production databases.
- Keep development and integration-test databases isolated.
- Use EF Core migrations for schema changes.
- Back up important data before performing maintenance.

## Database Setup Automation

A Windows batch script is provided to automate the local database setup using **Docker Compose**.

**Script location:**

`scripts/database/setup-database.bat`

Run the script from the repository root or by double-clicking the file.

The script automates the local setup process, including:

1. Restoring local .NET tools.
2. Restoring solution dependencies.
3. Building the solution.
4. Starting the SQL Server service using Docker Compose.
5. Applying EF Core migrations.
6. Verifying that `BorrowlyDb` exists.

**Requirements:**

- .NET 10 SDK.
- Docker Desktop installed and running.
- Docker Compose available through the Docker CLI (`docker compose`).
- Sufficient permissions to run Docker commands.

**Important notes:**

- The database runs in a Docker container managed by Docker Compose.
- Do not install or configure a separate SQL Server Express instance for this setup.
- The script does not drop or reset the database.
- Database persistence depends on the Docker volume configuration.

For manual container management, use the following commands from the directory containing the Compose file:

```powershell
docker compose up -d
docker compose ps
docker compose down
```

`docker compose down` stops and removes the Compose containers and network. It does not normally remove named volumes; do not use `docker compose down -v` unless you intentionally want to delete the persisted database volume.

**Requirements:**

- .NET 10 SDK.
- SQL Server Express running as `.\SQLEXPRESS`.
- Windows Authentication access to SQL Server.
- `sqlcmd` available in PATH.

The script does not drop or reset the database.

## 13. Current Implementation Status

| Component                | Status      |
| ------------------------ | ----------- |
| Domain entities          | Implemented |
| BorrowlyDbContext        | Implemented |
| Entity configurations    | Implemented |
| Initial migration        | Created     |
| SQL Server database      | Implemented |
| Database relationships   | Implemented |
| Constraints and indexes  | Implemented |
| RowVersion concurrency   | Implemented |
| Equipment soft deletion  | Implemented |
| Integration test project | Implemented |
| Database documentation   | Maintained  |

---

**Borrowly Database Documentation — End**
