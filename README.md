# Borrowly — Student Equipment Sharing Platform

Borrowly is a web application that allows university students in Lebanon to lend and borrow academic equipment, including calculators, Arduino kits, textbooks, and other study materials.

The project is being developed by a team of four as part of the _TechTalks C#/.NET Internship_.

## Technology Stack

| Component          | Technology                          |
| ------------------ | ----------------------------------- |
| Frontend           | React + Vite (JavaScript)           |
| Backend            | C# / ASP.NET Core Web API (.NET 10) |
| Database           | Microsoft SQL Server                |
| ORM                | Entity Framework Core 10            |
| Version Control    | Git + GitHub                        |
| Project Management | Jira                                |
| Documentation      | Notion                              |

## Project Structure

```text
techtalks-borrowly/
├── backend/
│   └── Borrowly.Api/
├── frontend/
│   ├── public/
│   ├── src/
│   ├── package.json
│   └── package-lock.json
├── docs/
├── .env.example
├── .gitignore
└── README.md
```

## Prerequisites

Before running Borrowly, make sure you have:

- Git
- Node.js and npm (Node.js 24 was used during initial setup)
- .NET 10 SDK
- Visual Studio Code or Visual Studio with .NET development support

Note: If you already have Git, Node.js, npm, .NET SDK, SQL Server, or an IDE installed from previous projects, you do not need to reinstall them. Check that your existing versions are compatible with Borrowly. Each developer must still restore Borrowly's project specific dependencies using npm ci and dotnet restore.

SQL Server will be required for developers working on database-dependent features once integration is configured.

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/AhmadKansour/techtalks-borrowly.git
cd techtalks-borrowly
```

This repository is private. GitHub access must be granted before cloning.

### 2. Run the React frontend

Open a terminal in the project root:

```bash
cd frontend
npm ci
npm run dev
```

If PowerShell blocks npm commands on Windows, use:

```powershell
npm.cmd ci
npm.cmd run dev
```

Open the local URL displayed in the terminal, typically:

http://localhost:5173/

### 3. Run the C# backend

Open a second terminal from the project root:

```bash
cd backend/Borrowly.Api
dotnet restore
dotnet run
```

The terminal will display the backend's local address.

To test the starter API, open:

`http://localhost:5195/weatherforecast`

The port may differ depending on your local configuration. Use the address shown in your terminal.

The WeatherForecast endpoint is starter code and will be replaced as Borrowly development progresses.

## Database Setup

Borrowly uses Microsoft SQL Server with Entity Framework Core 10.

The initial database infrastructure has been configured.

### Database Configuration

- Database name: `BorrowlyDb`
- Local development server: SQL Server Express (`.\SQLEXPRESS`)
- Authentication: Windows Authentication
- ORM: Entity Framework Core 10

### Setup Instructions

Follow the detailed instructions in:

[Database Setup Guide](docs/database/database-setup.md)

The guide explains how to:

- Configure a local SQL Server instance.
- Create the `BorrowlyDb` database.
- Configure the backend connection string.
- Restore .NET tools and dependencies.
- Run the backend API.
- Verify database connectivity.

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

Each team member should follow these steps:

1. Pull the latest changes from `main`.
2. Create a separate branch for the assigned Jira task.
3. Develop and test the changes locally.
4. Commit changes with a meaningful message.
5. Push the branch to GitHub.
6. Create a pull request for review.
7. Merge into `main` after approval.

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

**Initial development environment completed:**

- React frontend created and tested
- ASP.NET Core Web API created and tested
- Dependencies restored and backend build verified
- Initial project structure pushed to GitHub
- SQL Server database infrastructure configured.
- Entity Framework Core SQL Server integration configured.
- BorrowlyDb database creation script added.
- Database connection health endpoint implemented.
- Database setup documentation added.

**Pending:**

- SQL Server configuration
- Entity Framework Core integration
- Database migrations
- Team environment verification
- Development sprint planning and implementation

## Team

Developed by a four-member TechTalks internship team.

Development tasks, sprint progress, and responsibilities are managed through Jira.
