# Borrowly — Student Equipment Sharing Platform

Borrowly is a web application that allows university students in Lebanon to lend and borrow academic equipment, including calculators, Arduino kits, textbooks, and other study materials.

The project is being developed by a team of four as part of the **TechTalks C#/.NET Internship**.

## Technology Stack

| Component          | Technology                          |
| ------------------ | ----------------------------------- |
| Frontend           | React + Vite (JavaScript)           |
| Backend            | C# / ASP.NET Core Web API (.NET 10) |
| Database           | Microsoft SQL Server                |
| ORM                | Entity Framework Core 10            |
| Version Control    | Git + GitHub                        |
| CI                 | GitHub Actions                      |
| Containers         | Docker + Docker Compose             |
| Project Management | Jira                                |
| Documentation      | Notion                              |

## Project Structure

```text
techtalks-borrowly/
├── backend/
│   ├── Borrowly.Api/
│   ├── Borrowly.Application/
│   ├── Borrowly.Domain/
│   └── Borrowly.Infrastructure/
├── frontend/
├── tests/
│   ├── Borrowly.Domain.Tests/
│   └── Borrowly.Infrastructure.Tests/
├── docker/
│   └── migrations.Dockerfile
├── docs/
│   └── database/
├── scripts/
│   └── database/
│       └── setup-database.bat
├── .github/
│   └── workflows/
│       └── ci.yml
├── .config/
├── .env.example
├── docker-compose.yml
├── Borrowly.slnx
└── README.md
```

## Prerequisites

For traditional development:

- Git
- Node.js 22+ and npm
- .NET 10 SDK
- Microsoft SQL Server (SQL Server Express is supported)
- Visual Studio Code or Visual Studio

For Docker development:

- Docker Desktop
- Docker Compose

Restore project-specific dependencies using `npm ci` and `dotnet restore`.

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/AhmadKansour/techtalks-borrowly.git
cd techtalks-borrowly
```

This repository is private. GitHub access must be granted before cloning.

## Running with Docker

Docker Compose starts the frontend, backend, and SQL Server together. EF Core migrations are applied before the backend starts.

### 1. Configure environment

Copy the example environment file:

```powershell
Copy-Item .env.example .env
```

Edit `.env` and set a strong local SQL Server password for `MSSQL_SA_PASSWORD`.

Do not commit `.env` or share its credentials.

### 2. Build and start the application

From the project root:

```bash
docker compose up --build -d
```

Docker Compose starts:

- SQL Server on port `1433`.
- Database migrations before the API.
- Backend API on port `8080`.
- Frontend on port `5173`.

Open the frontend:

```text
http://localhost:5173
```

Backend:

```text
http://localhost:8080
```

### 3. View logs

```bash
docker compose logs -f
```

View a specific service:

```bash
docker compose logs -f backend
```

### 4. Stop the application

```bash
docker compose down
```

The SQL Server data volume is preserved. To remove the database volume as well:

```bash
docker compose down -v
```

**Warning:** The `-v` option deletes the persisted Docker database data.

### 5. Run database integration tests in Docker

The tests use a separate temporary database and do not use the application database.

```bash
docker compose --profile test run --build --rm tests
```

The test service starts SQL Server if needed, runs the .NET test project, and exits when the tests finish.

## Traditional Development (Without Docker)

Docker is optional. Developers can continue running each component locally.

### 1. Configure the database

Borrowly uses SQL Server and Entity Framework Core 10.

Default local database configuration:

- Database: `BorrowlyDb`
- Server: `.\SQLEXPRESS`
- Authentication: Windows Authentication

Make sure SQL Server Express and `sqlcmd` are installed and running.

Run the database setup script from the project root:

```powershell
.\scripts\database\setup-database.bat
```

The script restores .NET tools and dependencies, builds the solution, applies EF Core migrations, and verifies database availability.

For detailed instructions, see:

- [Database Setup Guide](docs/database/DATABASE_SETUP.md)
- [Database Documentation](docs/database/README.md)

### 2. Run the backend

Open a terminal from the project root:

```bash
cd backend/Borrowly.Api
dotnet restore
dotnet run
```

Use the local address displayed in the terminal.

### 3. Run the frontend

Open another terminal:

```bash
cd frontend
npm ci
npm run dev
```

If PowerShell blocks npm commands on Windows:

```powershell
npm.cmd ci
npm.cmd run dev
```

Open:

```text
http://localhost:5173
```

## Authentication & Test Accounts

Borrowly provides JWT authentication, Google Sign-In/Sign-Up, email verification, password recovery via Google SMTP, self-service profile & active session management, and an Admin Dashboard.

### Default Seeded Test Accounts

When the backend starts against SQL Server (`BorrowlyDb`), [DatabaseSeeder.cs](backend/Borrowly.Infrastructure/Persistence/DatabaseSeeder.cs) automatically creates two verified test accounts if they do not already exist:

| Role | Email | Password | Dashboard Route |
| --- | --- | --- | --- |
| **Admin** | `admin@gmail.com` | `Admin@12345` | `/admin` (User Management Dashboard) |
| **Student** | `student@gmail.com` | `Student@12345` | `/profile` (Student Profile & Sessions) |

> **Note:** Strong test passwords (`Admin@12345`, `Student@12345`) are used to satisfy Borrowly's password complexity policy (minimum 8 characters with uppercase, lowercase, and numeric characters).

### Environment Setup for Auth, Google SMTP & Google Sign-In

1. Copy `.env.example` to `.env` at the repository root.
2. Set `JWT_SECRET_KEY` (at least 32 random characters).
3. Configure Google SMTP (`SMTP_USERNAME`, `SMTP_PASSWORD` as a Google App Password, `SMTP_FROM_EMAIL`) for email verification and password reset codes.
4. Set `GOOGLE_CLIENT_ID` (from Google Cloud Console -> OAuth 2.0 Web Client ID) to enable the **Continue with Google** button on Login and Registration.

For full architecture, API endpoints, and security documentation, see [docs/backend/AUTHENTICATION.md](docs/backend/AUTHENTICATION.md).
## Database Setup

Configure `VITE_API_BASE_URL` for the local backend address when API integration is used.

## Automated Testing

Borrowly includes:

- Domain unit tests.
- Infrastructure integration tests using SQL Server.
- Database migration tests.
- Entity persistence, relationship, and constraint tests.

Infrastructure tests require a SQL Server connection to the `master` database. The test fixture creates and deletes its own temporary database.

Example for local SQL Server Express:

```powershell
$env:BORROWLY_TEST_BASE_CONNECTION_STRING = "Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"

dotnet test Borrowly.slnx --configuration Release
```

Do not point the test connection string at the development database.

## Continuous Integration

GitHub Actions runs automatically on:

- Pushes to `main` and `feature/**` branches.
- Pull requests targeting `main`.

The CI workflow performs:

1. Frontend dependency installation, ESLint, and production build.
2. .NET dependency restoration and solution build.
3. Domain and Infrastructure automated tests using a temporary SQL Server 2022 service.

Workflow file:

`.github/workflows/ci.yml`

Changes must pass the CI checks before they are considered ready for merging.

Automated deployment is not configured yet.
## Running with Docker

Borrowly can also be run using Docker Compose. This option starts the frontend, backend, and SQL Server database together.

### Prerequisites

- Docker Desktop installed and running.
- Docker Compose available.

### Setup

1. Clone the repository:

   ```bash
   git clone https://github.com/AhmadKansour/techtalks-borrowly.git
   cd techtalks-borrowly
   ```

2. Create your environment file:

   ```bash
   cp .env.example .env
   ```

3. Open `.env` and set a strong SQL Server password for `MSSQL_SA_PASSWORD`.

4. Start the application:

   ```bash
   docker compose up --build
   ```

### Application URLs

| Service               | URL                                       |
| --------------------- | ----------------------------------------- |
| Frontend              | http://localhost:5173                     |
| Backend API           | http://localhost:8080                     |
| Database Health Check | http://localhost:8080/api/database-health |

### Useful Docker Commands

Stop the containers:

```bash
docker compose down
```

Start the containers again:

```bash
docker compose up -d
```

View running containers:

```bash
docker compose ps
```

View application logs:

```bash
docker compose logs -f
```
~
Stop containers and remove the database volume:

```bash
docker compose down -v
```

**Warning:** The `-v` option deletes the persistent SQL Server data volume. Use it only when you intentionally want to remove the Docker database data.

## GitHub Collaboration Workflow

Each team member should:

1. Pull the latest changes from `main`.
2. Create a separate branch for the assigned Jira task.
3. Develop and test changes locally.
4. Commit changes with a meaningful message.
5. Push the branch to GitHub.
6. Create a pull request for review.
7. Merge into `main` after approval and successful CI checks.

Example:

```bash
git switch main
git pull origin main
git switch -c feature/equipment-listings
```

Do not commit directly to `main` for feature development.

Do not commit `node_modules`, `bin`, `obj`, passwords, or private environment configuration.

## Planned MVP Features

- Student registration and login
- Equipment listing and management
- Browse available equipment
- Borrowing requests
- Owner approval and rejection
- Prevention of overlapping approved bookings
- Handover confirmation
- Equipment return tracking
- Availability status updates

Payments, delivery, in-app chat, reviews, and native mobile applications are outside the MVP scope.

## Current Project Status


**Completed infrastructure:**

- React frontend and ASP.NET Core Web API project setup.
- .NET solution and dependency configuration.
- SQL Server database infrastructure configured.
- Entity Framework Core SQL Server integration.
- Database entities and configurations.
- Initial EF Core migration.
- Administrator return-finalization migration created.
- Database setup automation for Windows.
- Domain and Infrastructure test projects.
- Docker configuration for application services and database migrations.
- GitHub Actions CI workflow.

**Ongoing:**

- Application feature implementation.
- Frontend and backend integration.
- Database migration and runtime verification.
- Team environment verification.

- Development sprint planning and implementation

- Development sprint planning and implementation.
 fc1cc2fcb5aca4522ed5dc22f1d9913da98f38c3
