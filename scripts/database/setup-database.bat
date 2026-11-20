
@echo off
setlocal

title Borrowly Database Setup

echo ==========================================
echo        Borrowly Database Setup
echo ==========================================
echo.

cd /d "%~dp0\..\.."

if errorlevel 1 (
    echo [ERROR] Could not access the project root.
    exit /b 1
)

echo [1/5] Restoring local .NET tools...
dotnet tool restore
if errorlevel 1 goto :error

echo.
echo [2/5] Restoring API dependencies...
dotnet restore ".\Borrowly.slnx"
if errorlevel 1 goto :error

echo.
echo [3/5] Building the solution...
dotnet build ".\Borrowly.slnx" --no-restore
if errorlevel 1 goto :error

echo.
echo [4/5] Applying database migrations...
dotnet ef database update ^
    --project ".\backend\Borrowly.Infrastructure\Borrowly.Infrastructure.csproj" ^
    --startup-project ".\backend\Borrowly.Api\Borrowly.Api.csproj"

if errorlevel 1 goto :error

echo.
echo [5/5] Verifying database...
sqlcmd -S ".\SQLEXPRESS" -E -C -b -Q "IF DB_ID(N'BorrowlyDb') IS NULL THROW 50000, 'BorrowlyDb was not found.', 1; SELECT name, state_desc FROM sys.databases WHERE name = 'BorrowlyDb';"

if errorlevel 1 goto :error

echo.
echo ==========================================
echo Database setup completed successfully.
echo ==========================================
exit /b 0

:error
echo.
echo [ERROR] Database setup failed.
echo Review the error above before continuing.
exit /b 1
