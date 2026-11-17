# Borrowly - Student Equipment Sharing Platform

Borrowly is a student to student equipment sharing platform designed to help university students in Lebanon borrow and lend academic equipment such as calculators, Arduino kits, textbooks, and other study tools.

This project is developed by a four member team as part of the **TechTalks C#/.NET Internship**.

## Technology Stack

| Layer | Technology |
|---|---|
| Frontend | React + Vite (JavaScript) |
| Backend | C# / ASP.NET Core Web API (.NET 10) |
| Database | Microsoft SQL Server (planned) |
| ORM | Entity Framework Core (planned) |
| Version Control | Git and GitHub |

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

Before running the project, install:

- Git
- Node.js and npm
- .NET 10 SDK
- Visual Studio Code or Visual Studio (with appropriate .NET development support)

SQL Server will be required once database integration is configured.

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/AhmadKansour/techtalks-borrowly.git
cd techtalks-borrowly
```

The repository is private, so you must have GitHub access granted by the team leader.

### 2. Run the React frontend

Open a terminal in the repository root:

```bash
cd frontend
npm ci
npm run dev
```

On Windows PowerShell, use `npm.cmd ci` and `npm.cmd run dev` if PowerShell blocks npm scripts.

Open the local URL shown in the terminal, typically:

`http://localhost:5173/`

### 3. Run the C# backend

Open a **second terminal** from the repository root:

```bash
cd backend/Borrowly.Api
dotnet restore
dotnet run
```

The terminal will display the backend's local address.

To test the starter API, open:

`http://localhost:5195/weatherforecast`

The port `5195` is the initial development port on the team leader's machine. Use the actual port displayed in your own terminal if it differs.

The endpoint currently returns sample weather data and will be replaced when Borrowly features are implemented.

## Current Development Status

- React frontend scaffold created and tested
- ASP.NET Core Web API scaffold created and tested
- NuGet vulnerability check passed at initial setup
- SQL Server and Entity Framework Core integration pending
- Borrowly application features not yet implemented

## Team Collaboration

- Work on assigned Jira tasks.
- Create feature branches for development work.
- Open pull requests for review before merging into `main`.
- Do not commit passwords, connection strings containing credentials, or other secrets.
- Do not commit generated folders such as `node_modules`, `bin`, or `obj`.
- Pull the latest changes before starting new work.

## MVP Scope

The planned minimum viable product includes student registration, equipment listings, browsing, borrowing requests, owner approvals, handover confirmation, return tracking, and availability management.

Payments, delivery, in app chat, reviews, and native mobile applications are outside the initial MVP scope.

## Project Status

**Environment setup phase.** Feature implementation will begin following the team's agreed project planning and approval process.
