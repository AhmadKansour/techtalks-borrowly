@echo off
setlocal EnableDelayedExpansion

set "SCRIPT_DIR=%~dp0"
set "ROOT_DIR=%SCRIPT_DIR%..\.."
set "SQL_FILE=%SCRIPT_DIR%manage-admin.sql"

if not exist "%SQL_FILE%" (
    echo [ERROR] SQL file not found: "%SQL_FILE%"
    exit /b 1
)

REM Load .env variables if present in project root
if exist "%ROOT_DIR%\.env" (
    for /f "usebackq tokens=1,* delims==" %%A in ("%ROOT_DIR%\.env") do (
        set "line=%%A"
        if not "!line!"=="" if not "!line:~0,1!"=="#" (
            set "%%A=%%B"
        )
    )
)

echo Running "%SQL_FILE%" against local SQL Server Express (.\SQLEXPRESS)...
sqlcmd -S .\SQLEXPRESS -E -d BorrowlyDb -i "%SQL_FILE%"
if %errorlevel% equ 0 (
    echo [SUCCESS] Completed against .\SQLEXPRESS.
    exit /b 0
)

if defined MSSQL_SA_PASSWORD (
    echo Local SQLEXPRESS not reachable; trying Docker SQL Server on localhost,1433...
    sqlcmd -S localhost,1433 -U sa -P "%MSSQL_SA_PASSWORD%" -C -d BorrowlyDb -i "%SQL_FILE%"
    if %errorlevel% equ 0 (
        echo [SUCCESS] Completed against Docker SQL Server.
        exit /b 0
    )
)

echo [ERROR] Failed to execute SQL script. Check that SQL Server or Docker is running and sqlcmd is installed.
exit /b 1