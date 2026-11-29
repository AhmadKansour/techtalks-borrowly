# Borrowly — Student Equipment Sharing Platform

Borrowly is a web application that enables university students
in Lebanon to lend and borrow academic equipment, including
calculators, Arduino kits, textbooks, and other study materials.

The project is developed by a team of four as part of the
TechTalks C#/.NET Internship.

## Technology Stack

| Component | Technology |
| --- | --- |
| Frontend | React + Vite (JavaScript) |
| Backend | C# / ASP.NET Core Web API (.NET 10) |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core 10 |
| Authentication | JWT and Google OAuth 2.0 |
| Version Control | Git + GitHub |
| CI | GitHub Actions |
| Containers | Docker + Docker Compose |
| Project Management | Jira |
| Documentation | Notion and Markdown |

## Project Structure

```text
techtalks-borrowly/
|-- backend/
|   |-- Borrowly.Api/
|   |-- Borrowly.Application/
|   |-- Borrowly.Domain/
|   |-- Borrowly.Infrastructure/
|-- frontend/
|-- tests/
|   |-- Borrowly.Domain.Tests/
|   |-- Borrowly.Application.Tests/
|   |-- Borrowly.Infrastructure.Tests/
|   |-- Borrowly.Api.IntegrationTests/
|-- docker/
|-- docs/
|   |-- backend/
|   |-- database/
|-- scripts/
|-- .github/workflows/
|-- .config/
|-- .env.example
|-- docker-compose.yml
|-- Borrowly.slnx
|-- README.md
```

## Current Project Status

### Implemented

- Student registration and login.
- Email verification.
- JWT authentication and refresh token rotation.
- Password recovery and reset.
- Profile management.
- Active session management.
- Role-based authorization.
- Administrator dashboard and user management.
- Equipment listing creation, editing and removal API.
- Equipment browsing, filtering, sorting and pagination API.
- Equipment ownership validation.
- Default equipment category seeding.
- Swagger API documentation.
- Automated backend and frontend testing.
- Docker configuration and continuous integration.

### In Progress

- Equipment listing frontend.
- Equipment frontend and backend integration.

### Planned MVP Features

- Borrowing requests.
- Owner approval and rejection.
- Prevention of overlapping approved bookings.
- Handover confirmation.
- Equipment return tracking.
- Availability status updates.
- Equipment image management.
- Final integration testing and deployment preparation.

Payments, delivery, in-app chat, reviews, and native mobile
applications are outside the MVP scope.

## Prerequisites

### Local Development

- Git.
- Node.js 22.12+ or a compatible newer LTS version.
- npm.
- .NET 10 SDK.
- Microsoft SQL Server or SQL Server Express.
- Visual Studio Code or Visual Studio.

### Docker Development

- Docker Desktop.
- Docker Compose.

## Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/AhmadKansour/techtalks-borrowly.git
cd techtalks-borrowly
```

The repository is private. GitHub access must be granted
before cloning.

### 2. Configure Environment Variables

From the repository root:

```powershell
Copy-Item .env.example .env
```

If `.env` already exists, update it instead of overwriting it.

Configure the required values in `.env`.

| Variable | Purpose |
| --- | --- |
| CONNECTION_STRING | Local SQL Server connection |
| MSSQL_SA_PASSWORD | Docker SQL Server password |
| JWT_SECRET_KEY | JWT signing secret |
| JWT_ISSUER | JWT token issuer |
| JWT_AUDIENCE | JWT token audience |
| JWT_VERIFICATION_CODE_PEPPER | Optional verification code pepper |
| VITE_API_BASE_URL | Frontend API address |
| CORS_ALLOWED_ORIGINS | Allowed frontend origins |
| SMTP_HOST | SMTP server |
| SMTP_PORT | SMTP port |
| SMTP_ENABLE_SSL | SMTP encryption setting |
| SMTP_USERNAME | SMTP account |
| SMTP_PASSWORD | SMTP application password |
| SMTP_FROM_EMAIL | Sender email address |
| SMTP_FROM_NAME | Sender display name |
| GOOGLE_CLIENT_ID | Optional Google OAuth client ID |

Additional authentication security settings are documented
in `.env.example`.

Generate a secure JWT signing secret using PowerShell:

```powershell
$bytes = New-Object byte[] 64
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
[Convert]::ToBase64String($bytes)
```

Copy the generated value into `JWT_SECRET_KEY` in `.env`.

The JWT signing secret must contain at least 32 bytes.
Placeholder values must be replaced.

Never commit `.env`, passwords, signing keys, or other secrets.

## Local Development Without Docker

### 1. Restore Backend Dependencies

From the repository root:

```powershell
dotnet tool restore
dotnet restore Borrowly.slnx
dotnet build Borrowly.slnx
```

### 2. Configure SQL Server

The default local configuration uses:

- Server: `.\SQLEXPRESS`
- Database: `BorrowlyDb`
- Authentication: Windows Authentication

Ensure SQL Server is installed and running.

Update `CONNECTION_STRING` in `.env` if your SQL Server
configuration differs.

### 3. Apply Database Migrations

```powershell
dotnet ef database update --project backend/Borrowly.Infrastructure --startup-project backend/Borrowly.Api
```

Alternatively, Windows developers can use the database
setup script:

```powershell
.\scripts\database\setup-database.bat
```

Database migrations must be applied before starting the API.

EF Core migration callbacks initialize the default equipment
categories. Category seeding is idempotent and preserves
existing custom categories.

The API does not perform unconditional startup migrations.

See [Database Setup](docs/database/DATABASE_SETUP.md)
and [Category Seeding](docs/database/CATEGORY_SEEDING.md).

### 4. Start the Backend

From the repository root:

```powershell
dotnet run --project backend/Borrowly.Api --launch-profile http
```

The default local API address is:

http://localhost:5195

Development API documentation:

- Swagger UI: http://localhost:5195/swagger
- OpenAPI JSON: http://localhost:5195/openapi/v1.json

### 5. Start the Frontend

Open a separate terminal:

```powershell
cd frontend
npm ci
npm run dev
```

If PowerShell blocks npm commands:

```powershell
npm.cmd ci
npm.cmd run dev
```

Open:

http://localhost:5173

The default Vite development proxy forwards API requests
to the local backend on port 5195.

If using a custom backend address, configure the frontend
environment and Vite proxy accordingly.

## Authentication and Email Configuration

Borrowly supports:

- Student registration and email verification.
- Email and password authentication.
- JWT access and refresh tokens.
- Password recovery.
- Profile and session management.
- Administrator and Student authorization.
- Google OAuth authentication.

### Gmail SMTP

For Gmail-based email verification and password recovery:

1. Enable two-step verification on the Gmail account.
2. Generate a Google App Password.
3. Configure the following values in `.env`:

```text
SMTP_HOST=smtp.gmail.com
SMTP_PORT=587
SMTP_ENABLE_SSL=true
SMTP_USERNAME=YOUR_EMAIL
SMTP_PASSWORD=YOUR_APP_PASSWORD
SMTP_FROM_EMAIL=YOUR_EMAIL
SMTP_FROM_NAME=Borrowly
```

Use an application password, not your primary Gmail password.

Keep all credentials private.

### Google OAuth

Google OAuth requires a valid Web Application Client ID
from Google Cloud Console.

Configure `GOOGLE_CLIENT_ID` and the required authorized
origins before using Google authentication.

Google OAuth is optional for local email/password
development.

Live Google OAuth verification is currently deferred
pending credential configuration.

## Optional Development Test Accounts

Demo accounts are disabled by default.

To explicitly enable demo account seeding in a local
Development environment:

```powershell
$env:Database__SeedTestUsers = "true"

dotnet run --project backend/Borrowly.Api --launch-profile http
```

The following accounts are intended only for disposable
local development databases.

| Role | Email | Password |
| --- | --- | --- |
| Admin | admin@gmail.com | Admin@12345 |
| Student | student@gmail.com | Student@12345 |

Demo account seeding requires both the Development
environment and explicit configuration.

To disable demo account seeding:

```powershell
$env:Database__SeedTestUsers = "false"
```

Restart the backend after changing the setting.

Disabling seeding does not delete previously created accounts.

Never use these demo credentials in production or on
publicly accessible environments.

## Running with Docker

Docker Compose provides the frontend, backend, SQL Server,
and database migration services.

### 1. Configure Environment

Create `.env` from `.env.example` if it does not exist.

Set a strong `MSSQL_SA_PASSWORD`, a secure JWT signing secret,
and valid SMTP credentials when email functionality is needed.

Docker Compose uses its container-specific database
configuration.

### 2. Start Services

```bash
docker compose up --build -d
```

The migration service applies database migrations before
the backend starts.

### Application URLs

| Service | Address |
| --- | --- |
| Frontend | http://localhost:5173 |
| Backend | http://localhost:8080 |
| SQL Server | localhost:1433 |
| Database health | http://localhost:8080/api/database-health |

### Useful Commands

```bash
docker compose ps
docker compose logs -f
docker compose logs -f backend
docker compose down
```

To intentionally delete the persisted database volume:

```bash
docker compose down -v
```

Warning: This permanently removes the Docker database data.

Demo account seeding is disabled by default in Docker.

## Equipment API

Equipment endpoints require Student authentication.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | /api/v1/categories | List equipment categories |
| GET | /api/v1/equipment | Browse equipment |
| POST | /api/v1/equipment | Create equipment |
| GET | /api/v1/equipment/mine | List owned equipment |
| GET | /api/v1/equipment/{id} | Get equipment details |
| PUT | /api/v1/equipment/{id} | Update equipment |
| DELETE | /api/v1/equipment/{id} | Remove equipment |

Equipment browsing supports search, category filtering,
availability filtering, sorting and pagination.

Equipment updates and removals enforce ownership and
active borrowing restrictions.

The frontend should include the latest RowVersion when
updating equipment to support concurrency protection.

Equipment image management and borrowing workflows
are not yet implemented.

## Automated Testing

The backend includes:

- Domain unit tests.
- Application unit tests.
- SQL Server infrastructure integration tests.
- API integration tests.
- Authentication and authorization tests.
- Equipment listing tests.
- Database migration and persistence tests.

### Backend Tests

Configure a connection to the SQL Server master database:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"

dotnet test Borrowly.slnx --logger "console;verbosity=minimal"
```

The test fixtures create and remove temporary databases.

Never point the test connection string at the development
or production application database.

### Frontend Checks

```powershell
cd frontend
npm.cmd ci
npm.cmd run lint
npm.cmd run build
```

### Docker Database Tests

```bash
docker compose --profile test run --build --rm tests
```

### Sprint 2 Validation

Validation performed on November 29, 2026:

- Backend tests: 254 passed, 0 failed, 0 skipped.
- Backend build: successful, with two non-blocking
  xUnit analyzer warnings.
- GitHub CI: six successful checks.
- Local authentication integration: passed.
- Live Google OAuth: deferred.
- Equipment frontend integration: pending.

These results represent the Sprint 2 validation checkpoint,
not a guarantee of future build results.

## Continuous Integration

GitHub Actions validates:

- Frontend dependency installation.
- Frontend lint and production build.
- Backend dependency restoration and solution build.
- Backend automated tests.
- Docker Compose configuration and image builds.

All required CI checks must pass before merging
pull requests into main.

Automated production deployment is not configured.

## GitHub Collaboration Workflow

Each team member should:

1. Synchronize their local main branch.
2. Create a branch for the assigned Jira task.
3. Implement and test changes locally.
4. Commit changes with meaningful messages.
5. Push the branch to GitHub.
6. Create a pull request.
7. Request a review.
8. Merge after approval and successful CI checks.

Example:

```bash
git switch main
git pull origin main
git switch -c feature/equipment-listings
```

Do not commit directly to main for feature development.

Never commit node_modules, bin, obj, environment secrets,
or private credentials.

## Project Documentation

- [Documentation Index](docs/README.md)
- [Backend Architecture](docs/backend/ARCHITECTURE.md)
- [Authentication](docs/backend/AUTHENTICATION.md)
- [Equipment Listings](docs/backend/EQUIPMENT_LISTINGS.md)
- [Equipment API Reference](docs/backend/EQUIPMENT_API_REFERENCE.md)
- [Equipment Testing](docs/backend/EQUIPMENT_TESTING.md)
- [Database Documentation](docs/database/README.md)
- [Database Setup](docs/database/DATABASE_SETUP.md)
- [Database Design](docs/database/DATABASE_DESIGN.md)
- [Category Seeding](docs/database/CATEGORY_SEEDING.md)

## Project Management

The team uses Jira for sprint planning, task assignments,
and progress tracking.

Notion is used for project requirements, technical design,
meeting notes, and sprint reports.

GitHub is used for source control, code reviews, and
continuous integration.