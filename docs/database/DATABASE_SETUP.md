
# Borrowly — Database Setup Guide

**Document Version:** 1.1  
**Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-22  
**Database:** BorrowlyDb  
**Database Engine:** Microsoft SQL Server  
**ORM:** Entity Framework Core 10  
**Backend:** ASP.NET Core / .NET 10  
**Status:** Configuration implemented — verification pending

---

## 1. Purpose

This guide explains how to configure and verify the Borrowly database environment.

Two development approaches are supported:

1. SQL Server Express or another compatible SQL Server instance installed locally.
2. SQL Server 2022 running through Docker Compose.

The guide covers database connections, .NET tools, EF Core migrations, verification, testing, and troubleshooting.

EF Core migrations are the source of truth for the database schema.

---

## 2. Technology

| Component | Technology |
| --- | --- |
| Database Engine | Microsoft SQL Server |
| Local Database Options | SQL Server Express or SQL Server 2022 via Docker |
| Database Name | BorrowlyDb |
| Backend | ASP.NET Core Web API |
| Runtime | .NET 10 |
| ORM | Entity Framework Core 10 |
| Authentication | Windows Authentication (local) or SQL Server Authentication (Docker) |
| Schema Management | EF Core Migrations |

---

## 3. Prerequisites

### Common Requirements

- Git and the Borrowly repository.
- .NET 10 SDK for local .NET development.
- Repository-local .NET tools for local migration commands.

Verify .NET:

```powershell
dotnet --version
```

### Option A — Local SQL Server

Install SQL Server Express, Developer, or another compatible SQL Server instance.

Install `sqlcmd` if you want to run the verification commands in this guide.

For SQL Server Express, verify connectivity:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT @@VERSION;"
```

Replace `.\SQLEXPRESS` if your instance name differs.

### Option B — Docker

Install Docker Desktop with Docker Compose.

Verify Docker:

```powershell
docker --version
docker compose version
```

Ensure Docker Desktop is running before starting the services.

---

## 4. Database Creation Strategy

Borrowly uses EF Core migrations to create and update its schema.

The initial migration already exists in:

`backend/Borrowly.Infrastructure/Persistence/Migrations/`

It is named:

`20261120125608_InitialCreate`

Developers should not generate another initial migration.

Instead, apply the existing migration to their configured database.

The database contains seven core application tables:

1. `USER`
2. `CATEGORY`
3. `EQUIPMENT`
4. `EQUIPMENT_IMAGE`
5. `BORROWING_REQUEST`
6. `HANDOVER_RECORD`
7. `RETURN_RECORD`

EF Core also maintains `__EFMigrationsHistory`.

---

## 5. Configure the Connection String

### Option A — Local SQL Server Express

For local development, configure `DefaultConnection` using the API's development configuration or user secrets.

Example development configuration:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BorrowlyDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

A suitable development configuration location is:

`backend/Borrowly.Api/appsettings.Development.json`

Use the actual SQL Server instance name on your machine.

Windows Authentication does not require a SQL Server username or password.

### Option B — Docker

The Docker Compose configuration supplies the backend connection string through:

`ConnectionStrings__DefaultConnection`

This connects to the SQL Server service named `db`.

From the repository root, create your local environment file:

```powershell
Copy-Item .env.example .env
```

Edit `.env` and replace the placeholder password with a strong local SQL Server password.

Do not commit `.env`.

The Docker configuration uses SQL Server Authentication for its database connection.

**Security:** `TrustServerCertificate=True` is intended for the local development environment. Production should use a properly trusted TLS certificate.

---

## 6. Restore Local .NET Tools

For local .NET development, run these commands from the repository root:

```powershell
dotnet tool restore
```

Verify EF Core CLI:

```powershell
dotnet ef --version
```

The repository must contain a valid local tool manifest for `dotnet tool restore` to succeed.

If the tool is missing, resolve the manifest or installation issue before continuing.

---

## 7. Restore and Build the Backend

From the repository root:

```powershell
dotnet restore Borrowly.slnx
```

Build:

```powershell
dotnet build Borrowly.slnx
```

The build should complete successfully before applying migrations.

Do not treat the presence of project files as proof that the solution builds successfully.

---

## 8. Review the Existing Initial Migration

The initial migration has already been generated.

Do not run `dotnet ef migrations add InitialCreate` again.

Before applying it to a shared environment, verify that the migration includes:

- Seven core application tables.
- Primary and foreign keys.
- Required and optional columns.
- Unique constraints and indexes.
- Check constraints.
- Filtered uniqueness for active borrowing requests.
- SQL Server rowversion columns.
- Explicit foreign-key delete behaviors.

The active borrowing constraint and concurrency behavior must be verified through integration tests.

### Creating Future Migrations

Only create a new migration after approved model changes:

```powershell
dotnet ef migrations add MigrationName --project backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project backend\Borrowly.Api\Borrowly.Api.csproj --output-dir Persistence\Migrations
```

Replace `MigrationName` with a meaningful description.

Review the generated migration before committing it.

---

## 9. Apply Database Migrations

### Option A — Local SQL Server

From the repository root:

```powershell
dotnet ef database update --project backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project backend\Borrowly.Api\Borrowly.Api.csproj
```

This applies pending migrations using the configured `DefaultConnection`.

The SQL Server account must have the required permissions.

### Option B — Docker

Start the environment:

```powershell
docker compose up --build -d
```

The Docker Compose configuration defines:

| Service | Responsibility |
| --- | --- |
| `db` | SQL Server 2022 |
| `migrate` | EF Core database migrations |
| `backend` | ASP.NET Core API |
| `frontend` | React/Vite application |
| `tests` | Optional infrastructure integration tests |

The `migrate` service is configured to wait for the database health check.

The backend is configured to wait for successful migration completion.

Verify the actual startup behavior using the commands in the next section.

---

## 10. Verify the Database

### Local SQL Server Express

Check that BorrowlyDb exists:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT name, state_desc FROM sys.databases WHERE name = 'BorrowlyDb';"
```

List database tables:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -d BorrowlyDb -Q "SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;"
```

Check migration history:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -d BorrowlyDb -Q "SELECT * FROM __EFMigrationsHistory;"
```

### Docker

Check service status:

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

A successful migration container exit and a running backend are important verification checkpoints.

If migrations fail, inspect the logs before continuing.

---

## 11. Run the Backend

### Local Development

Start the API:

```powershell
dotnet run --project backend\Borrowly.Api\Borrowly.Api.csproj --no-launch-profile --urls http://localhost:5050
```

Keep the terminal open.

In another terminal, test the database health endpoint:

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

The endpoint should return HTTP 200 when the configured health check succeeds.

### Docker Development

The Docker Compose configuration exposes:

- Backend: `http://localhost:8080`
- Frontend: `http://localhost:5173`

Test the backend health endpoint:

```powershell
curl.exe -i http://localhost:8080/api/database-health
```

These endpoints must be tested in the running environment before their availability can be confirmed.

---

## 12. Database Integration Tests

Borrowly includes two test projects:

- `tests/Borrowly.Domain.Tests`
- `tests/Borrowly.Infrastructure.Tests`

### Run Domain Tests

```powershell
dotnet test tests\Borrowly.Domain.Tests\Borrowly.Domain.Tests.csproj
```

### Run Infrastructure Tests

Infrastructure tests require a reachable SQL Server instance.

For local SQL Server Express:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
```

Run:

```powershell
dotnet test tests\Borrowly.Infrastructure.Tests\Borrowly.Infrastructure.Tests.csproj
```

### Run All Solution Tests

```powershell
dotnet test Borrowly.slnx
```

### Run Infrastructure Tests Through Docker

```powershell
docker compose --profile test run --rm tests
```

The test service must be built successfully and its database connection must be verified.

**Important:** Infrastructure tests create temporary databases. Never point the test fixture at a production or shared database server where database creation and deletion are unsafe.

---

## 13. Troubleshooting

### SQL Server connection fails

- Confirm the SQL Server service is running.
- Verify the server or instance name.
- Check the connection string.
- Verify authentication and permissions.
- For Docker, check `docker compose logs db`.

### Docker database is unhealthy

- Check SQL Server startup logs.
- Verify the configured password meets SQL Server requirements.
- Check the health-check command and available `sqlcmd` executable.
- Allow sufficient time for the database to initialize.

### Migration container fails

- Inspect `docker compose logs migrate`.
- Verify the repository-local EF Core tool manifest.
- Confirm the startup and Infrastructure projects build.
- Verify SQL Server connectivity.
- Check the configured database credentials.

### EF Core tools are unavailable

Run:

```powershell
dotnet tool restore
dotnet ef --version
```

### Migration command cannot find DbContext

Verify:

- Infrastructure project path.
- API startup project path.
- Project references.
- EF Core design-time configuration.
- Connection string.

### Database update fails

- Read the complete exception.
- Confirm SQL Server permissions.
- Review the migration.
- Check for schema conflicts.
- Do not manually edit migration history to hide errors.

### Backend cannot connect to SQL Server

- Verify that migrations completed.
- Check the backend connection string.
- Confirm the database service is reachable.
- Inspect backend logs.

---

## 14. Team Setup Notes

Every developer should:

1. Pull the latest approved branch.
2. Choose local SQL Server or Docker.
3. Configure the appropriate database connection.
4. Restore and build the solution if developing locally.
5. Apply EF Core migrations or verify Docker migration completion.
6. Verify the database schema.
7. Run the applicable tests.
8. Start the backend.
9. Verify database connectivity.
10. Report failures with logs and reproduction steps.

Do not merge database changes solely because documentation and migration files exist.

Builds, tests, and migrations must be verified.

---

## 15. Database Reset Warning

Resetting a database deletes its data.

Never reset shared, staging, or production databases.

Before executing destructive commands:

- Confirm the target server.
- Confirm the database name.
- Confirm that the data is disposable.
- Back up important information when necessary.

Do not use `dotnet ef database drop` or Docker volume deletion commands without explicitly confirming the target environment.

---

## 16. Change History

| Version | Date | Author | Description |
| --- | --- | --- | --- |
| 1.0 | 2026-11-19 | Mohamed Hammoud | Initial local database setup guide using EF Core migrations |
| 1.1 | 2026-11-22 | Team review | Added Docker setup, corrected migration workflow, test instructions, and verification requirements |

---

**End of Document**
