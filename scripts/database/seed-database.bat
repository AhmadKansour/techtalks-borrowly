@echo off
setlocal enabledelayedexpansion

title Borrowly Database Seeder

echo ==========================================
echo        Borrowly Database Seeder
echo ==========================================
echo.

cd /d "%~dp0\..\.."
if errorlevel 1 goto :error

set SEED_SQL_FILE=scripts\database\seed-data.sql
set SQL_SERVER_INSTANCE=.\SQLEXPRESS
set DB_NAME=BorrowlyDb

if not exist "%SEED_SQL_FILE%" (
    echo [ERROR] Seed SQL script not found at %SEED_SQL_FILE%.
    goto :error
)

echo [1/4] Checking SQLCMD utility...
where sqlcmd >nul 2>&1
if errorlevel 1 (
    echo [ERROR] 'sqlcmd' utility is not installed or not in PATH.
    echo Please install Microsoft Command Line Utilities for SQL Server.
    goto :error
)

echo [2/4] Verifying database connection...

rem Check if custom server passed as first argument
if not "%~1"=="" set SQL_SERVER_INSTANCE=%~1
if not "%~2"=="" set DB_NAME=%~2

echo Target SQL Server: %SQL_SERVER_INSTANCE%
echo Target Database:   %DB_NAME%

rem Attempt connection with Windows Authentication (-E)
sqlcmd -S "%SQL_SERVER_INSTANCE%" -E -Q "SELECT 1" -b -o nul >nul 2>&1
if not errorlevel 1 (
    echo Connected to SQL Server via Windows Authentication.
    set AUTH_FLAGS=-E
    goto :apply_seed
)

rem If Windows Auth fails, check if .env has MSSQL_SA_PASSWORD
if exist ".env" (
    for /f "usebackq tokens=1,* delims==" %%A in (".env") do (
        if "%%A"=="MSSQL_SA_PASSWORD" (
            set SA_PWD=%%B
        )
    )
)

if not "%SA_PWD%"=="" (
    sqlcmd -S "%SQL_SERVER_INSTANCE%" -U sa -P "!SA_PWD!" -C -Q "SELECT 1" -b -o nul >nul 2>&1
    if not errorlevel 1 (
        echo Connected to SQL Server using SQL authentication (sa).
        set AUTH_FLAGS=-U sa -P "!SA_PWD!" -C
        goto :apply_seed
    )
)

echo [ERROR] Could not establish connection to SQL Server (%SQL_SERVER_INSTANCE%).
echo Ensure SQL Server is running and accessible.
goto :error

:apply_seed
echo.
echo [3/4] Ensuring database schema and migrations are up to date...
where dotnet >nul 2>&1
if not errorlevel 1 (
    echo Applying pending migrations via EF Core...
    dotnet ef database update --project backend\Borrowly.Infrastructure --startup-project backend\Borrowly.Api --no-build >nul 2>&1
    if errorlevel 1 (
        echo [INFO] Running standard dotnet ef database update with build...
        dotnet ef database update --project backend\Borrowly.Infrastructure --startup-project backend\Borrowly.Api
    )
)

echo.
echo [4/4] Executing seed data script (%SEED_SQL_FILE%)...
sqlcmd -S "%SQL_SERVER_INSTANCE%" -d "%DB_NAME%" %AUTH_FLAGS% -I -i "%SEED_SQL_FILE%"
if errorlevel 1 goto :error

echo.
echo ==========================================
echo Database seeding completed successfully!
echo ==========================================
echo.
echo Database '%DB_NAME%' on '%SQL_SERVER_INSTANCE%' is populated with realistic test data.
exit /b 0

:error
echo.
echo [ERROR] Database seeding failed.
echo Please review the errors above.
exit /b 1
