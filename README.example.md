# Borrowly — Student Equipment Sharing Platform

Borrowly is a full-stack university equipment-sharing platform built with **ASP.NET Core 10**, **Entity Framework Core 10**, **SQL Server**, and **React 19 + Vite**. Students can register, verify their email or sign in with Google, manage their profile and active sessions, and lend/borrow academic equipment with full auditability.

---

## Technology Stack

| Layer | Technology |
| --- | --- |
| **Frontend** | React 19, Vite 8, React Router DOM, Axios, Vitest + React Testing Library |
| **Backend** | C# / ASP.NET Core 10 Web API (Clean Architecture) |
| **Database** | Microsoft SQL Server 2022 / SQL Server Express + EF Core 10 |
| **Authentication** | JWT Bearer + Rotating Refresh Tokens, `SecurityStamp` validation, Google OAuth 2.0, Google SMTP OTPs |
| **DevOps & CI** | Docker + Docker Compose, GitHub Actions (`.github/workflows/ci.yml`) |

---

## Quick Start (Local Development)

### 1. Configure Environment Variables

```powershell
Copy-Item .env.example .env
```

Edit `.env` and configure:
- `JWT_SECRET_KEY` (at least 32 random characters)
- `SMTP_USERNAME`, `SMTP_PASSWORD` (Google App Password), `SMTP_FROM_EMAIL` for email verification & password reset OTPs
- `GOOGLE_CLIENT_ID` (Google Cloud OAuth 2.0 Web Client ID) for **Continue with Google**

### 2. Initialize Database & Run Backend

```powershell
.\scripts\database\setup-database.bat
dotnet run --project backend/Borrowly.Api/Borrowly.Api.csproj
```

On startup, `DatabaseSeeder` creates two verified test accounts if absent:

| Role | Email | Password | Default Route |
| --- | --- | --- | --- |
| **Admin** | `admin@gmail.com` | `Admin@12345` | `/admin` |
| **Student** | `student@gmail.com` | `Student@12345` | `/profile` |

### 3. Run Frontend

```powershell
cd frontend
npm ci
npm run dev
```

Open `http://localhost:5173`.

---

## Running with Docker Compose

```powershell
Copy-Item .env.example .env
docker compose up --build -d
```

Services: Frontend (`http://localhost:5173`), Backend API (`http://localhost:8080`), SQL Server (`localhost:1433`).

---

## Automated Testing

```powershell
# Full .NET test suite (Domain, Application, Infrastructure, HTTP API & Security Integration)
$env:BORROWLY_TEST_BASE_CONNECTION_STRING="Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
dotnet test Borrowly.slnx --configuration Release

# Frontend unit tests, lint, and build
cd frontend
npm test
npm run lint
npm run build
```

---

## Documentation

Full architecture, design rationale, API contracts, database ADRs, and QA audit reports live in [`docs/`](docs/README.md):

- [Documentation Hub](docs/README.md)
- [Product Requirements (PRD)](docs/PRD.md)
- [Technical Design Document (TDD)](docs/TDD.md)
- [Authentication & Security Reference](docs/backend/AUTHENTICATION.md)
- [Testing & Security Audit Report](docs/report_test_backend.md)
