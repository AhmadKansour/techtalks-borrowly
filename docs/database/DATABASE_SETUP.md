# Borrowly — Database Setup Guide

**Document Version:** 1.0  
**Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-19  
**Database:** BorrowlyDb  
**Database Engine:** Microsoft SQL Server  
**ORM:** Entity Framework Core  
**Backend:** ASP.NET Core / .NET 10

---

## 1. Purpose

This guide explains how to configure the Borrowly database environment on a developer's local machine.

It covers:

- SQL Server prerequisites.
- Local database connection configuration.
- .NET tool restoration.
- Backend build.
- EF Core migration commands.
- Database creation and update.
- Database verification.
- Common troubleshooting steps.

The database schema is managed through Entity Framework Core migrations.

---

## 2. Technology

| Component | Technology |
|---|---|
| Database Engine | Microsoft SQL Server |
| Local Instance | SQL Server Express |
| Database Name | BorrowlyDb |
| Backend | ASP.NET Core Web API |
| Runtime | .NET 10 |
| ORM | Entity Framework Core |
| Authentication | Windows Authentication |
| Schema Management | EF Core Migrations |

---

## 3. Prerequisites

Install and verify:

- .NET 10 SDK.
- Microsoft SQL Server Express, Developer, or another compatible SQL Server instance.
- SQL Server command-line utility (`sqlcmd`).
- Repository local .NET tools.

Check the .NET SDK:

```powershell
dotnet --version
```

Check SQL Server connectivity:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT @@VERSION;"
```

The SQL Server service must be running.

The local SQL Server instance used by this project is:

```text
.\SQLEXPRESS
```

If your instance has a different name, replace it in the commands and connection string.

---

## 4. Database Creation Strategy

Borrowly uses Entity Framework Core migrations as the source of truth for its database schema.

The developer does not need to manually create the seven tables.

After the initial migration is available, the following command creates the database if it does not exist and applies the migration:

```powershell
dotnet ef database update
```

This requires the configured SQL Server account to have sufficient permission to create and modify the database.

Do not create a second competing set of table-creation SQL scripts.

---

## 5. Configure the Connection String

Open the API configuration:

```text
backend/Borrowly.Api/appsettings.json
```

The local development connection string should use Windows Authentication:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BorrowlyDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

This connection string does not require a SQL Server username or password.

If your SQL Server instance has a different name, update the `Server` value.

Examples:

```text
Server=.\SQLEXPRESS
Server=.
```

**Security note:** `TrustServerCertificate=True` is intended for local development. Production environments must use a properly configured trusted TLS certificate.

Never commit production credentials or sensitive connection strings.

---

## 6. Restore Local .NET Tools

From the repository root:

```powershell
dotnet tool restore
```

Verify the EF Core CLI:

```powershell
dotnet ef --version
```

The EF Core CLI version should be compatible with the project's EF Core packages.

---

## 7. Restore and Build the Backend

Restore the API project:

```powershell
dotnet restore backend\Borrowly.Api\Borrowly.Api.csproj
```

Build the complete solution:

```powershell
dotnet build Borrowly.slnx
```

The build must complete successfully before creating or applying migrations.

---

## 8. Create the Initial Migration

After BorrowlyDbContext and all entity configurations are implemented, create the initial migration from the repository root.

Example:

```powershell
dotnet ef migrations add InitialCreate --project backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project backend\Borrowly.Api\Borrowly.Api.csproj --output-dir Persistence\Migrations
```

The exact command must match the final location of the DbContext and the configured migrations assembly.

Review the generated migration before applying it.

Verify that it includes:

- Seven core tables.
- Primary keys.
- Foreign keys.
- Required and optional columns.
- Unique constraints and indexes.
- Check constraints.
- Filtered unique active-borrowing index.
- SQL Server rowversion columns.
- Explicit delete behaviors.

Do not apply a migration that does not match the approved database design.

---

## 9. Apply the Migration

From the repository root:

```powershell
dotnet ef database update --project backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project backend\Borrowly.Api\Borrowly.Api.csproj
```

This command creates BorrowlyDb if it does not exist and applies the pending migrations, provided the SQL Server account has the necessary permissions.

---

## 10. Verify the Database

Check that the database exists:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -Q "SELECT name, state_desc FROM sys.databases WHERE name = 'BorrowlyDb';"
```

List the tables:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -d BorrowlyDb -Q "SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME;"
```

Check migration history:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -d BorrowlyDb -Q "SELECT * FROM __EFMigrationsHistory;"
```

Verify that all expected core tables exist.

The `__EFMigrationsHistory` table must contain the migration that was applied.

---

## 11. Run the Backend

After the database migration has been applied:

```powershell
dotnet run --project backend\Borrowly.Api\Borrowly.Api.csproj --no-launch-profile --urls http://localhost:5050
```

Keep the API terminal open.

In another terminal, test the database health endpoint:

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

The endpoint should return HTTP 200 when the API can connect to the database.

If the endpoint is not yet implemented or configured, do not treat its absence as proof that the database migration failed. Verify SQL Server connectivity and migration history independently.

---

## 12. Troubleshooting

### SQL Server connection fails

- Confirm that SQL Server is running.
- Verify the instance name.
- Confirm that the connection string uses the correct server.
- Verify that the Windows account can connect to the instance.

### Database does not exist

Apply the initial migration:

```powershell
dotnet ef database update --project backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj --startup-project backend\Borrowly.Api\Borrowly.Api.csproj
```

### EF Core tools are unavailable

Run:

```powershell
dotnet tool restore
```

Then:

```powershell
dotnet ef --version
```

### Migration command cannot find the DbContext

Verify:

- The DbContext project.
- The API startup project.
- The Infrastructure project reference.
- The configured connection string.
- The design-time DbContext creation configuration, if required.

### Database update fails

- Inspect the complete exception.
- Confirm SQL Server permissions.
- Confirm the migration is compatible with the current database.
- Check whether the migration was partially applied.
- Do not manually edit migration history to hide an error.

---

## 13. Team Setup Notes

Every developer should:

1. Pull the latest project changes.
2. Install and start a local SQL Server instance.
3. Verify SQL Server connectivity.
4. Configure the local connection string.
5. Restore local .NET tools.
6. Restore and build the solution.
7. Apply EF Core migrations.
8. Verify the seven core tables.
9. Run database integration tests when available.
10. Start the API and verify database connectivity.

---

## 14. Database Reset Warning

Resetting the local database deletes its data.

Only reset a database when the developer has confirmed that its contents are disposable.

Do not use destructive database reset commands against shared, staging, or production environments.

The database reset procedure must be reviewed before execution.

---

## 15. Change History

| Version | Date | Author | Description |
|---|---|---|---|
| 1.0 | 2026-11-19 | Mohamed Hammoud | Initial local database setup guide using EF Core migrations. |

---

**End of Document**