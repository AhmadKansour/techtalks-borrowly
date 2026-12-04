# Borrowly Documentation Hub

Welcome to the engineering documentation for **Borrowly** — a university student equipment-sharing platform built with **ASP.NET Core 10**, **Entity Framework Core 10**, **SQL Server**, and **React 19 + Vite**.

---

## Documentation Map

| Document | Audience | Purpose |
| --- | --- | --- |
| **[Product Requirements (PRD)](PRD.md)** | Product, QA, Engineers | Problem statement, personas, functional requirements, non-functional SLAs, and scope boundaries |
| **[Technical Design (TDD)](TDD.md)** | All Engineers | System architecture, Clean Architecture rationale, technology trade-offs, domain flows, CI/CD, and Docker topology |
| **[Backend Architecture](backend/ARCHITECTURE.md)** | Backend Engineers | Layer responsibilities, SOLID/OOD patterns, middleware pipeline, `.env` loading, rate limiting, and seeding |
| **[Authentication & Security Reference](backend/AUTHENTICATION.md)** | Backend, Frontend, Security | JWT + Refresh Token rotation, `SecurityStamp` enforcement, Google OAuth 2.0, 3-step Password Reset, and full REST API contract |
| **[Equipment Listings](backend/EQUIPMENT_LISTINGS.md)** | Backend Engineers | Listing lifecycle, authorization, persistence and concurrency |
| **[Equipment API Reference](backend/EQUIPMENT_API_REFERENCE.md)** | Frontend, Backend | Routes, request and response contracts, and error codes |
| **[Equipment API Testing](backend/EQUIPMENT_TESTING.md)** | QA, Backend | Swagger workflow, test cases and observed integration results |
| **[Category Seeding](database/CATEGORY_SEEDING.md)** | Backend, DBAs | Default catalog initialization and SQL Server verification |
| **[Frontend Architecture](frontend/ARCHITECTURE.md)** | Frontend Engineers | React 19 routing, `AuthContext`, single-flight Axios token refresh, RBAC guards, theme tokens, and Vitest suite |
| **[Database Documentation](database/README.md)** | Backend, DBAs | Schema design, ER model, SQL Server setup scripts, database testing, and ADRs (`ADR-001`–`ADR-006`) |
| **[Testing & Security Audit Report](report_test_backend.md)** | QA, Security, Reviewers | Complete 253-test execution report, 30 security attack tests, 20 threat reviews, bug fixes, and Cobertura coverage |
| **[MVP Completion Report](MVP_COMPLETION_REPORT.md)** | All Stakeholders | Borrowing lifecycle, concurrency protection, dispute resolution, Sprint 3 verification and remaining acceptance scope |
| **[Project Changelog](CHANGELOG.md)** | All Stakeholders | Chronological milestone history from Domain Foundation to Borrowing MVP integration |
| **[Project README](../README.md)** | All Engineers | Project setup, API reference, implemented functionality and verification commands |

---

## High-Level System Context

```mermaid
flowchart LR
    Student["Student / Admin Browser\n(React 19 + Vite)"] -->|HTTPS + Bearer JWT| Api["Borrowly.Api\n(ASP.NET Core 10)"]
    Student -->|OAuth ID Token| Google["Google Identity Services"]
    Google -.->|JWKS Verification| Api
    Api -->|EF Core 10| Sql["SQL Server\n(BorrowlyDb)"]
    Api -->|STARTTLS :587| Smtp["Google SMTP\n(Verification & Reset OTPs)"]
```

---

## Quick Verification Commands

```powershell
# Backend build & all .NET tests (requires SQL Server Express)
$env:BORROWLY_TEST_BASE_CONNECTION_STRING="Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True;"
dotnet test Borrowly.slnx --configuration Release

# Frontend unit tests, lint, and production bundle
cd frontend
npm test
npm run lint
npm run build
```
