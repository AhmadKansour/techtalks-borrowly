# Borrowly — Database Setup Guide

This guide explains how to configure the Borrowly database environment on a developer's local machine.

## 1. Technology

- Database: Microsoft SQL Server
- Local development instance: SQL Server Express
- Database name: `BorrowlyDb`
- Backend: ASP.NET Core Web API (.NET 10)
- ORM: Entity Framework Core
- Authentication: Windows Authentication

## 2. Prerequisites

Install and verify the following:

- .NET 10 SDK
- Microsoft SQL Server Express, Developer, or another compatible SQL Server instance
- SQL Server command-line utility (`sqlcmd`)

Check the .NET SDK:

```powershell
dotnet --version
```

Check that the SQL Server service is running. For the default local Express instance, the service is usually named `MSSQL$SQLEXPRESS`.

## 3. Create the Database

From the repository root, run:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -b -i "scripts\database\01-create-database.sql"
```

The script creates `BorrowlyDb` only if it does not already exist. It does not delete or reset an existing database.

If your SQL Server instance has a different name, replace `.\SQLEXPRESS` with your instance name.

The expected database status is:

```text
BorrowlyDb    ONLINE
```

## 4. Configure the Connection String

Open:

`backend/Borrowly.Api/appsettings.json`

The default local development connection string is:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BorrowlyDb;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
}
```

If your SQL Server instance has a different name, update the `Server` value.

For example:

- Default Express instance: `Server=.\\SQLEXPRESS`
- Default local SQL Server instance: `Server=.`

This configuration uses Windows Authentication, so it does not require a SQL Server username or password.

**Important:** `TrustServerCertificate=True` is intended for local development only. Production environments must use an appropriately configured trusted TLS certificate. Never commit production credentials or sensitive connection strings to the repository.

## 5. Restore Local .NET Tools

From the repository root:

```powershell
dotnet tool restore
```

This restores the repository's local .NET tools, including the pinned Entity Framework Core CLI version.

Verify:

```powershell
dotnet ef --version
```

## 6. Restore and Build the Backend

Restore dependencies:

```powershell
dotnet restore backend\Borrowly.Api\Borrowly.Api.csproj
```

Build the project:

```powershell
dotnet build backend\Borrowly.Api\Borrowly.Api.csproj
```

The build should complete successfully.

## 7. Run the Backend

Start the API:

```powershell
dotnet run --project backend\Borrowly.Api\Borrowly.Api.csproj --no-launch-profile --urls http://localhost:5050
```

Keep this terminal open while testing the API.

## 8. Verify the Database Connection

Open another terminal and run:

```powershell
curl.exe -i http://localhost:5050/api/database-health
```

Expected response:

```json
{
  "status": "Connected",
  "database": "BorrowlyDb"
}
```

The endpoint returns HTTP `200 OK` when the API can connect to the database.

If the database is unavailable, it returns HTTP `503`.

## 9. Troubleshooting

### SQL Server connection fails

- Confirm that the SQL Server service is running.
- Verify the SQL Server instance name.
- Make sure the connection string's `Server` value matches your local instance.

### Database does not exist

Run the database creation script again:

```powershell
sqlcmd -S ".\SQLEXPRESS" -E -C -b -i "scripts\database\01-create-database.sql"
```

### Windows Authentication fails

Make sure your Windows account has permission to connect to the SQL Server instance and access `BorrowlyDb`.

### API cannot connect

- Check the connection string in `appsettings.json`.
- Confirm that SQL Server is running.
- Check the API terminal for connection errors.
- Retry the database health endpoint.

## 10. Current Scope

This setup establishes the database infrastructure and verifies connectivity between the ASP.NET Core API and SQL Server.

It intentionally does **not** create:

- Application entities
- Database tables
- Entity Framework migrations
- Domain-specific database schema

These will be implemented in subsequent development tasks.

## 11. Team Setup Notes

Every developer should:

1. Pull the latest changes from the `main` branch after this setup is merged.
2. Install and start a local SQL Server instance.
3. Run the database creation script.
4. Update the connection string's `Server` value if necessary.
5. Restore local .NET tools.
6. Restore and build the backend.
7. Run the API and verify the database health endpoint.
