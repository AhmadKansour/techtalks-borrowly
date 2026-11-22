
@echo off
setlocal

title Borrowly Docker Setup

echo ==========================================
echo        Borrowly Docker Setup
echo ==========================================
echo.

cd /d "%~dp0\..\.."
if errorlevel 1 goto :error

echo [1/5] Checking Docker...

where docker >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Docker is not installed or unavailable.
    goto :error
)

docker info >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Docker Desktop is not running.
    goto :error
)

echo.
echo [2/5] Checking environment configuration...

if not exist ".env" (
    if not exist ".env.example" (
        echo [ERROR] .env.example was not found.
        goto :error
    )

    copy ".env.example" ".env" >nul
    echo Created .env from .env.example.
    echo.
    echo [ACTION REQUIRED] Edit .env and set a strong MSSQL_SA_PASSWORD.
    echo Then run this script again.
    exit /b 1
)

findstr /C:"MSSQL_SA_PASSWORD=REPLACE_WITH_STRONG_LOCAL_PASSWORD" ".env" >nul
if not errorlevel 1 (
    echo [ERROR] Replace the placeholder SQL Server password in .env.
    goto :error
)

echo.
echo [3/5] Validating Docker Compose...

docker compose config --quiet
if errorlevel 1 goto :error

echo.
echo [4/5] Building and starting Borrowly...

docker compose up --build -d
if errorlevel 1 goto :error

echo.
echo [5/5] Checking container status...

docker compose ps -a
if errorlevel 1 goto :error

echo.
echo ==========================================
echo Docker startup command completed.
echo ==========================================
echo.
echo Verify migrations:
echo   docker compose logs migrate
echo.
echo Verify backend:
echo   docker compose logs backend
echo.
echo Frontend: http://localhost:5173
echo Backend:  http://localhost:8080
echo.
exit /b 0

:error
echo.
echo [ERROR] Borrowly Docker setup failed.
echo Review the error above before continuing.
exit /b 1
