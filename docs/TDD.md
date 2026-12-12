# Borrowly — Technical Design Document (TDD)

**TechTalks | Software Engineering Internship — November–December 2026**

---

## Document Control

| Field | Team Response |
| --- | --- |
| Project Name | Borrowly |
| Development Track | C# / .NET |
| Team Leader | Ahmad Kansour |
| Team Members | Waed Kassem, Mouhamad Hammoud, Mohamad Assaad |
| TDD Version | 1.2 |
| Related PRD Version | 1.3 |
| Last Updated | December 12, 2026 |
| Review Status | Updated Draft — Pending Final Review |
| Implementation Baseline | 1fce383 |
| Documentation Baseline | 1cd5005 |
| Final Delivery Date | December 22, 2026 |

### Document Purpose

This document describes the technical design and implementation of Borrowly, including its technology stack, architecture, database design, API interfaces, security mechanisms, business rules, testing strategy and deployment environment.

The document reflects the current implementation following the integration of PR #17 and identifies outstanding technical requirements that must be addressed before final project acceptance.

### Executive Summary

Borrowly is a student to student equipment-sharing platform that allows university students to list, discover, request, lend and return academic equipment through a structured borrowing lifecycle.

The application follows Clean Architecture principles using ASP.NET Core, React, Entity Framework Core and Microsoft SQL Server. It also provides authentication, administrator management, dispute resolution, real-time notifications and borrowing-related communication.

---

## Requirements Traceability

The identifiers below match PRD v1.3 Section 4. Evidence is feature-level; final integrated acceptance remains pending under BOR-174.

| PRD requirement | Technical implementation | Verification and outstanding work |
| --- | --- | --- |
| R1 — Student Registration and Authentication | AuthService, AuthController, USER, REFRESH_TOKEN, EMAIL_VERIFICATION_CODE, JWT | Authentication and session tests; BOR-160 recorded Done; final security review pending |
| R2 — Equipment Listing and Discovery | EquipmentService, EquipmentController, CATEGORY, EQUIPMENT, EQUIPMENT_IMAGE | Listing and discovery tests; image management and responsive acceptance pending (BOR-149) |
| R3 — Borrowing Request and Owner Decision | BorrowingService, BORROWING_REQUEST, notifications, filtered unique indexes | Request and decision tests; final concurrency review (BOR-144) and acceptance pending |
| R4 — Handover and Return Confirmation | HANDOVER_RECORD, RETURN_RECORD, borrowing and dispute workflows | Confirmation and dispute tests; integrated acceptance pending |
| R5 — Borrowing Status and Equipment Availability | Equipment and BorrowingRequest state transitions, rowversion, active borrowing index | Lifecycle and authorization tests; final concurrency and Docker persistence verification pending |

Additional implemented capabilities include notifications and borrowing chat. Formal acceptance of the expanded scope remains pending.

---

# 1. Technology Stack

## 1.1 Selected Technologies

| Component | Technology | Version |
| --- | --- | --- |
| Backend Language | C# | .NET 10 target |
| Backend Framework | ASP.NET Core Web API | .NET 10 |
| Frontend Framework | React | ^19.3.1 |
| Frontend Build Tool | Vite | ^8.3.6 |
| Frontend Routing | React Router DOM | ^7.18.7 |
| HTTP Client | Axios | ^1.21.1 |
| Database | Microsoft SQL Server | 2022 Docker image |
| ORM | Entity Framework Core | 10.0.14 |
| Authentication | JWT Bearer Authentication | 10.0.14 |
| Google Authentication | Google.Apis.Auth | 1.78.0 |
| Real Time Communication | ASP.NET Core SignalR | .NET 10 backend |
| SignalR Client | @microsoft/signalr | ^11.0.0 |
| Email Service | SMTP | Configurable |
| API Documentation | OpenAPI / Swagger UI | OpenAPI 2.7.5 / Swagger UI 11.0.1 |
| Backend Testing | xUnit | 2.9.3 |
| Frontend Testing | Vitest | ^5.1.1 |
| UI Testing | React Testing Library | ^16.3.3 |
| Code Quality | ESLint | ^10.14.0 |
| Containerization | Docker and Docker Compose | Installed development versions |
| Version Control | Git and GitHub | — |
| Project Management | Jira | — |
| Documentation | Notion and Markdown | — |

Frontend versions represent the dependency declarations in package.json.

## 1.2 Technology Selection Rationale

**ASP.NET Core and C#**

ASP.NET Core provides a structured framework for developing REST APIs, implementing authentication and authorization, managing dependencies and supporting scalable backend applications.

**React**

React enables reusable UI components, client-side navigation and dynamic user interfaces.

**Microsoft SQL Server**

SQL Server provides relational data storage, transactions, foreign key constraints, indexing and concurrency mechanisms required for managing borrowing operations.

**Entity Framework Core**

EF Core simplifies database access, entity mapping, migrations and repository implementation.

**SignalR**

SignalR enables real-time communication between the backend and connected clients, supporting borrowing chat and immediate notification updates.

**Docker Compose**

Docker Compose defines a consistent development environment containing the database, migration service, backend and frontend.

## 1.3 External Services

| Service | Purpose |
| --- | --- |
| Google Identity Services | Google authentication |
| SMTP Server | Email verification and password recovery |
| GitHub | Source control and continuous integration |

External equipment image storage is required by ADR-006 but has not yet been implemented and verified.

---

# 2. System Architecture

## 2.1 Architectural Approach

Borrowly follows Clean Architecture principles, separating business logic from infrastructure and presentation concerns.

The backend consists of four main projects:

- Borrowly.Domain
- Borrowly.Application
- Borrowly.Infrastructure
- Borrowly.Api

The frontend is implemented as a separate React application.

## 2.2 Architecture Diagram

```
                   STUDENT / ADMIN
                          |
                          v
                 REACT FRONTEND
                React + Vite + Axios
                          |
                 REST API / SignalR
                          |
                          v
                  BORROWLY.API
             Controllers and Middleware
                    SignalR Hubs
                          |
                          v
               BORROWLY.APPLICATION
              Services and Interfaces
                          |
                          v
                 BORROWLY.DOMAIN
             Entities and Business Rules

        BORROWLY.INFRASTRUCTURE
        Implements Application Interfaces
                  |
        +---------+---------+
        |         |         |
        v         v         v
     SQL Server  SMTP     Google
       EF Core   Email    Identity
```

The API acts as the composition root and configures infrastructure implementations through dependency injection.

The Domain layer remains independent of external infrastructure.

## 2.3 Layer Responsibilities

### Domain Layer

Contains core business entities, enumerations and domain rules.

Responsibilities:

- Define business entities.
- Enforce domain invariants.
- Manage valid state transitions.
- Protect entity integrity.
- Remain independent of databases and external services.

### Application Layer

Contains application services, DTOs, interfaces, validation and business workflows.

Responsibilities:

- Coordinate borrowing operations.
- Validate application requests.
- Enforce ownership and authorization rules.
- Coordinate repository operations.
- Manage notifications and chat workflows.
- Handle application-level exceptions.

### Infrastructure Layer

Contains implementations of application interfaces.

Responsibilities:

- Entity Framework Core database access.
- Repository implementation.
- Database migrations and seeding.
- JWT generation.
- Password hashing.
- SMTP email delivery.
- Google token validation.

### API Layer

Provides the application's HTTP and real-time communication interfaces.

Responsibilities:

- REST API controllers.
- Authentication and authorization middleware.
- Dependency injection.
- Exception handling.
- CORS configuration.
- Rate limiting.
- SignalR hubs.
- OpenAPI documentation.

### Frontend Layer

Provides the user-facing application.

Responsibilities:

- Registration and authentication interfaces.
- Equipment browsing and management.
- Borrowing request management.
- Handover and return confirmation.
- Notifications and real-time chat.
- Administrator dashboard.
- Client-side validation and navigation.

## 2.4 Dependency Rules

| Project | Project Dependencies |
| --- | --- |
| Borrowly.Domain | None |
| Borrowly.Application | Borrowly.Domain |
| Borrowly.Infrastructure | Borrowly.Domain, Borrowly.Application |
| Borrowly.Api | Borrowly.Application, Borrowly.Infrastructure |
| Frontend | Backend REST API and SignalR interfaces |

## 2.5 Design Patterns

| Pattern | Application |
| --- | --- |
| Clean Architecture | Separation of domain, application, infrastructure and API layers |
| Repository Pattern | Database access abstraction |
| Unit of Work | Coordination of database operations and transactions |
| Dependency Injection | Service registration and dependency management |
| DTO Pattern | Separation of API contracts from domain entities |
| Middleware Pattern | Authentication, security and exception handling |
| Observer / Publish-Subscribe | Real-time notifications and chat events |
| Single-Flight Refresh | Prevention of concurrent frontend token refresh requests |

---

# 3. Data Model and Entity Relationship Diagram

## 3.1 Entity Overview

The current implementation contains 12 domain entities.

| Entity | Purpose |
| --- | --- |
| User | Stores student and administrator accounts |
| Category | Stores equipment categories |
| Equipment | Stores equipment listings |
| EquipmentImage | Stores equipment image references and metadata |
| BorrowingRequest | Stores borrowing requests and lifecycle information |
| HandoverRecord | Stores handover confirmations |
| ReturnRecord | Stores return confirmations and disputes |
| RefreshToken | Stores authentication session information |
| EmailVerificationCode | Supports email verification and authentication code workflows |
| Notification | Stores in-app notifications |
| BorrowingChat | Stores borrowing conversation and moderation information |
| ChatMessage | Stores messages associated with borrowing conversations |

## 3.2 Logical Entity Relationship Model

| Parent table | Dependent table | Foreign key | Cardinality | Delete behavior |
| --- | --- | --- | --- | --- |
| USER | EQUIPMENT | OwnerId | 1 to 0..many | Restrict |
| USER | BORROWING_REQUEST | BorrowerId | 1 to 0..many | Restrict |
| CATEGORY | EQUIPMENT | CategoryId | 1 to 0..many | Restrict |
| EQUIPMENT | EQUIPMENT_IMAGE | EquipmentId | 1 to 0..many | Restrict |
| EQUIPMENT | BORROWING_REQUEST | EquipmentId | 1 to 0..many | Restrict |
| BORROWING_REQUEST | HANDOVER_RECORD | RequestId | 1 to 0..1 | Restrict |
| BORROWING_REQUEST | RETURN_RECORD | RequestId | 1 to 0..1 | Restrict |
| USER | REFRESH_TOKEN | UserId | 1 to 0..many | Restrict |
| USER | EMAIL_VERIFICATION_CODE | UserId | 1 to 0..many | Restrict |
| USER | NOTIFICATION | RecipientUserId | 1 to 0..many | Restrict |
| USER | NOTIFICATION | SenderUserId | 0..1 to 0..many | Restrict |
| BORROWING_REQUEST | BORROWING_CHAT | RequestId | 1 to 0..1 | Restrict |
| BORROWING_CHAT | CHAT_MESSAGE | RequestId | 1 to 0..many | Cascade |
| USER | CHAT_MESSAGE | SenderUserId | 1 to 0..many | Restrict |
| USER | RETURN_RECORD | ResolvedByAdminId | 0..1 to 0..many | Restrict |
| USER | RETURN_RECORD | FinalizedByAdminId | 0..1 to 0..many | Restrict |
| USER | EQUIPMENT | RemovedByUserId | 0..1 to 0..many | Restrict |
| USER | USER | SuspendedByUserId | 0..1 to 0..many | Restrict |
| USER | USER | DeletedByUserId | 0..1 to 0..many | Restrict |

Chat moderation actor IDs and notification related-entity identifiers are scalar references, not configured foreign keys. Equipment images have a zero-to-many database relationship; the required one-to-four product rule is not enforced by that relationship.

## 3.3 ER Diagram

```mermaid
erDiagram
    USER ||--o{ EQUIPMENT : owns
    USER ||--o{ BORROWING_REQUEST : submits
    CATEGORY ||--o{ EQUIPMENT : categorizes
    EQUIPMENT ||--o{ EQUIPMENT_IMAGE : contains
    EQUIPMENT ||--o{ BORROWING_REQUEST : receives
    BORROWING_REQUEST ||--o| HANDOVER_RECORD : handover
    BORROWING_REQUEST ||--o| RETURN_RECORD : return_record
    USER ||--o{ REFRESH_TOKEN : sessions
    USER ||--o{ EMAIL_VERIFICATION_CODE : verification
    USER ||--o{ NOTIFICATION : receives
    USER o|--o{ NOTIFICATION : sends
    BORROWING_REQUEST ||--o| BORROWING_CHAT : chat
    BORROWING_CHAT ||--o{ CHAT_MESSAGE : messages
    USER ||--o{ CHAT_MESSAGE : writes
    USER o|--o{ RETURN_RECORD : resolves
    USER o|--o{ RETURN_RECORD : finalizes
    USER o|--o{ EQUIPMENT : removes
    USER o|--o{ USER : suspends
    USER o|--o{ USER : deletes
    BORROWING_CHAT {
        int RequestId PK, FK
    }
    BORROWING_REQUEST {
        int RequestId PK
        int RequestId PK
        int BorrowerId FK
        int EquipmentId FK
    }
    CATEGORY {
        int CategoryId PK
        int CategoryId PK
    }
    CHAT_MESSAGE {
        int ChatMessageId PK
        int ChatMessageId PK
        int RequestId FK
        int SenderUserId FK
    }
    EMAIL_VERIFICATION_CODE {
        int VerificationCodeId PK
        int VerificationCodeId PK
        int UserId FK
    }
    EQUIPMENT {
        int EquipmentId PK
        int EquipmentId PK
        int CategoryId FK
        int OwnerId FK
        int RemovedByUserId FK
    }
    EQUIPMENT_IMAGE {
        int ImageId PK
        int ImageId PK
        int EquipmentId FK
    }
    HANDOVER_RECORD {
        int RequestId PK, FK
    }
    NOTIFICATION {
        int NotificationId PK
        int NotificationId PK
        int RecipientUserId FK
        int SenderUserId FK
    }
    REFRESH_TOKEN {
        int RefreshTokenId PK
        int RefreshTokenId PK
        int UserId FK
    }
    RETURN_RECORD {
        int RequestId PK, FK
        int FinalizedByAdminId FK
        int ResolvedByAdminId FK
    }
    USER {
        int UserId PK
        int UserId PK
        int DeletedByUserId FK
        int SuspendedByUserId FK
    }
```

Verified against the exported EF Core model snapshot; live database verification remains pending.

---

# 4. Database Schema

## 4.1 Database Configuration

| Property | Value |
| --- | --- |
| Database Engine | Microsoft SQL Server |
| Database Name | BorrowlyDb |
| ORM | Entity Framework Core |
| Schema Management | EF Core Migrations |
| Standard Environment | Docker Compose |
| Alternative Environment | SQL Server Express |
| Concurrency Design | SQL Server rowversion and transactional operations |

## 4.2 Core Entity Specifications

The following column definitions are derived from the exported EF Core model snapshot, not a live database inspection.

### BorrowingChat — BORROWING_CHAT

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| RequestId | int | No | PK / FK |
| AdminReviewReason | nvarchar(500) | Yes | — |
| AdminReviewRequestedAt | datetime2 | Yes | — |
| AdminReviewRequestedByUserId | int | Yes | — |
| BlockReason | nvarchar(500) | Yes | — |
| BlockedAt | datetime2 | Yes | — |
| BlockedByAdminId | int | Yes | — |
| CreatedAt | datetime2 | No | — |
| DeletedAt | datetime2 | Yes | — |
| DeletedByAdminId | int | Yes | — |
| IsAdminReviewRequested | bit | No | — |
| IsBlocked | bit | No | — |
| IsDeleted | bit | No | — |

### BorrowingRequest — BORROWING_REQUEST

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| RequestId | int | No | PK |
| RequestId | int | No | PK |
| ApprovedDurationDays | int | Yes | — |
| BorrowerId | int | No | FK |
| CancelledAt | datetime2 | Yes | — |
| DecidedAt | datetime2 | Yes | — |
| EquipmentId | int | No | FK |
| RequestedAt | datetime2 | No | — |
| RequestedDurationDays | int | No | — |
| RowVersion | rowversion | No | — |
| Status | nvarchar(20) | No | — |

### Category — CATEGORY

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| CategoryId | int | No | PK |
| CategoryId | int | No | PK |
| Name | nvarchar(60) | No | — |

### ChatMessage — CHAT_MESSAGE

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| ChatMessageId | int | No | PK |
| ChatMessageId | int | No | PK |
| Content | nvarchar(2000) | No | — |
| RequestId | int | No | FK |
| SenderUserId | int | No | FK |
| SentAt | datetime2 | No | — |

### EmailVerificationCode — EMAIL_VERIFICATION_CODE

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| VerificationCodeId | int | No | PK |
| VerificationCodeId | int | No | PK |
| AttemptCount | int | No | — |
| CodeHash | nvarchar(128) | No | — |
| CreatedAt | datetime2 | No | — |
| ExpiresAt | datetime2 | No | — |
| IsUsed | bit | No | — |
| MaxAttempts | int | No | — |
| Purpose | nvarchar(30) | No | — |
| UsedAt | datetime2 | Yes | — |
| UserId | int | No | FK |

### Equipment — EQUIPMENT

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| EquipmentId | int | No | PK |
| EquipmentId | int | No | PK |
| AvailabilityStatus | nvarchar(20) | No | — |
| CategoryId | int | No | FK |
| CreatedAt | datetime2 | No | — |
| Description | nvarchar(2000) | No | — |
| IsRemoved | bit | No | — |
| OwnerId | int | No | FK |
| RemovalReason | nvarchar(300) | Yes | — |
| RemovedAt | datetime2 | Yes | — |
| RemovedByUserId | int | Yes | FK |
| RowVersion | rowversion | No | — |
| Title | nvarchar(120) | No | — |
| UpdatedAt | datetime2 | Yes | — |

### EquipmentImage — EQUIPMENT_IMAGE

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| ImageId | int | No | PK |
| ImageId | int | No | PK |
| DisplayOrder | int | No | — |
| EquipmentId | int | No | FK |
| ImageUrl | nvarchar(500) | No | — |
| UploadedAt | datetime2 | No | — |

### HandoverRecord — HANDOVER_RECORD

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| RequestId | int | No | PK / FK |
| BorrowerConfirmedAt | datetime2 | Yes | — |
| CompletedAt | datetime2 | Yes | — |
| OwnerConfirmedAt | datetime2 | Yes | — |

### Notification — NOTIFICATION

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| NotificationId | int | No | PK |
| NotificationId | int | No | PK |
| CreatedAt | datetime2 | No | — |
| IsRead | bit | No | — |
| Message | nvarchar(1000) | No | — |
| ReadAt | datetime2 | Yes | — |
| RecipientUserId | int | No | FK |
| RelatedEntityId | int | Yes | — |
| RelatedEntityType | nvarchar(60) | Yes | — |
| SenderUserId | int | Yes | FK |
| Title | nvarchar(150) | No | — |
| Type | nvarchar(40) | No | — |

### RefreshToken — REFRESH_TOKEN

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| RefreshTokenId | int | No | PK |
| RefreshTokenId | int | No | PK |
| CreatedAt | datetime2 | No | — |
| CreatedByIp | nvarchar(45) | Yes | — |
| ExpiresAt | datetime2 | No | — |
| ReplacedByTokenHash | nvarchar(128) | Yes | — |
| RevokedAt | datetime2 | Yes | — |
| RevokedReason | nvarchar(200) | Yes | — |
| TokenHash | nvarchar(128) | No | — |
| UserAgent | nvarchar(300) | Yes | — |
| UserId | int | No | FK |

### ReturnRecord — RETURN_RECORD

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| RequestId | int | No | PK / FK |
| BorrowerConfirmedAt | datetime2 | Yes | — |
| CompletedAt | datetime2 | Yes | — |
| DisputeReason | nvarchar(500) | Yes | — |
| DisputeStatus | nvarchar(20) | No | — |
| FinalizedByAdminId | int | Yes | FK |
| OwnerConfirmedAt | datetime2 | Yes | — |
| ResolutionNote | nvarchar(1000) | Yes | — |
| ResolvedAt | datetime2 | Yes | — |
| ResolvedByAdminId | int | Yes | FK |

### User — USER

| Column | SQL type | Nullable | Key |
| --- | --- | --- | --- |
| UserId | int | No | PK |
| UserId | int | No | PK |
| AuthProvider | nvarchar(20) | No | — |
| CreatedAt | datetime2 | No | — |
| DeletedAt | datetime2 | Yes | — |
| DeletedByUserId | int | Yes | FK |
| Email | nvarchar(254) | No | — |
| EmailVerifiedAt | datetime2 | Yes | — |
| ExternalProviderId | nvarchar(200) | Yes | — |
| FailedLoginAttempts | int | No | — |
| FullName | nvarchar(100) | No | — |
| IsDeleted | bit | No | — |
| IsEmailVerified | bit | No | — |
| IsSuspended | bit | No | — |
| LockoutEnd | datetime2 | Yes | — |
| PasswordHash | nvarchar(255) | No | — |
| PhoneNumber | nvarchar(30) | Yes | — |
| Role | nvarchar(20) | No | — |
| SecurityStamp | nvarchar(64) | No | — |
| SuspendedAt | datetime2 | Yes | — |
| SuspendedByUserId | int | Yes | FK |
| SuspensionReason | nvarchar(300) | Yes | — |
| UpdatedAt | datetime2 | Yes | — |

## 4.3 Database Integrity

- Unique indexes: user email, non-null phone number, non-null external provider identity (provider and ID), category name and refresh token hash.
- Filtered unique index on BORROWING_REQUEST.EquipmentId for Approved and HandedOver statuses.
- Filtered unique index UX_BORROWING_REQUEST_Pending on EquipmentId and BorrowerId for Pending status.
- Rowversion concurrency tokens on EQUIPMENT and BORROWING_REQUEST.
- Check constraints enforce positive requested/approved durations, nonnegative image display order, consistent equipment removal metadata and return dispute text limits.
- Foreign key deletion is restricted except chat-to-message cascade.
- Image count limits are not enforced by the reviewed schema.

These definitions are confirmed in the exported model snapshot. Final migration execution, concurrency behavior and integrated acceptance remain pending.

## 4.4 Equipment Image Storage Policy

ADR-006 defines the following requirements:

| Requirement | Policy |
| --- | --- |
| Minimum Images | 1 |
| Maximum Images | 4 |
| Images Required at Creation | Yes |
| Draft Listings | Not supported |
| Binary File Storage | Outside SQL Server |
| Image Metadata | SQL Server |
| Image Count Enforcement | Transactional and concurrency-safe |

Current implementation status:

- EquipmentImage entity: Implemented.
- Image URL response mapping: Implemented.
- Image upload API: Outstanding.
- Image deletion API: Outstanding.
- Image reordering API: Outstanding.
- External storage integration: Outstanding.
- Image count enforcement: Not verified.

These gaps must be resolved or formally accepted as scope exceptions before final acceptance.

## 4.5 Database Migrations and Seeding

Database schema changes are managed through EF Core migrations.

The Docker environment includes a dedicated migration service that initializes the database before backend startup.

Default category seeding is independent of development demo-account seeding.

Development test accounts are created only when the appropriate configuration is explicitly enabled.

Clean database initialization and category seeding must be verified under BOR-168.

---

# 5. API and Interface Design

## 5.1 API Design Principles

Borrowly uses REST-based HTTP endpoints with JSON request and response bodies.

The API follows these principles:

- Resource-oriented endpoints.
- Appropriate HTTP methods.
- Authentication for protected operations.
- Role-based authorization.
- Server-side request validation.
- Consistent error responses.
- DTO-based API contracts.
- Versioned routes for equipment and borrowing modules.

## 5.2 Authentication Endpoints

Base route: `/api/auth`

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | /providers | Retrieve authentication provider configuration |
| POST | /register | Register a student |
| POST | /verify-email | Verify an email address |
| POST | /resend-verification | Resend verification code |
| POST | /login | Authenticate using credentials |
| POST | /google | Authenticate using Google |
| POST | /forgot-password | Request password recovery |
| POST | /verify-reset-code | Verify password recovery code |
| POST | /reset-password | Reset password |
| POST | /refresh | Refresh authentication tokens |
| POST | /logout | Revoke current session |
| POST | /logout-all | Revoke all user sessions |

## 5.3 Profile Endpoints

Base route: `/api/profile`

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | / | Retrieve current profile |
| PUT | / | Update current profile |
| PUT | /password | Change or configure password |
| GET | /sessions | Retrieve active sessions |
| DELETE | /sessions/{sessionId} | Revoke a specific session |

## 5.4 Equipment Endpoints

Base route: `/api/v1/equipment`

Access: Student role.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| POST | / | Create equipment listing |
| GET | / | Browse and filter equipment |
| GET | /mine | Retrieve owned equipment |
| GET | /{id} | Retrieve equipment details |
| PUT | /{id} | Update equipment |
| DELETE | /{id} | Remove equipment |

The current equipment creation endpoint accepts a JSON request. Dedicated image management endpoints are not exposed in the reviewed implementation.

## 5.5 Category Endpoints

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | /api/v1/categories | Retrieve equipment categories |

Access: Student role.

## 5.6 Borrowing Endpoints

Base route: `/api/v1/borrowing-requests`

Access: Student role.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| POST | / | Submit borrowing request |
| GET | /outgoing | Retrieve submitted requests |
| GET | /incoming | Retrieve received requests |
| POST | /{id}/approve | Approve borrowing request |
| POST | /{id}/reject | Reject borrowing request |
| POST | /{id}/cancel | Cancel borrowing request |
| POST | /{id}/handover/confirm | Confirm handover |
| POST | /{id}/return/confirm | Confirm return |
| POST | /{id}/dispute | Open return dispute |

## 5.7 Administrator Endpoints

Base route: `/api/admin`

Access: Admin role.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | /dashboard | Retrieve administration statistics |
| GET | /users | Retrieve users |
| GET | /users/{id} | Retrieve user details |
| POST | /users | Create user |
| PUT | /users/{id}/role | Update user role |
| POST | /users/{id}/suspend | Suspend user |
| POST | /users/{id}/reactivate | Reactivate user |
| DELETE | /users/{id} | Soft delete user |

## 5.8 Dispute Management Endpoints

Base route: `/api/admin/disputes`

Access: Admin role.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | / | Retrieve disputes |
| POST | /{requestId}/resolve | Resolve dispute |
| POST | /{requestId}/finalize | Finalize disputed return |

## 5.9 Notification Endpoints

Base route: `/api/v1/notifications`

Access: Authenticated users, with broadcasting restricted to administrators.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | / | Retrieve notification inbox |
| GET | /unread-count | Retrieve unread count |
| GET | /recipients | Retrieve eligible recipients |
| POST | / | Send direct notification |
| POST | /broadcast | Send administrator broadcast |
| POST | /{id}/read | Mark notification as read |
| POST | /read-all | Mark all notifications as read |

## 5.10 Borrowing Chat Endpoints

Base route: `/api/v1/borrowing-requests/{requestId}/chat`

Access: Authorized borrowing participants.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | / | Retrieve conversation |
| POST | /messages | Send message |
| POST | /report | Request administrator review |

## 5.11 Chat Moderation Endpoints

Base route: `/api/admin/chats`

Access: Admin role.

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | / | Retrieve reported conversations |
| GET | /{requestId} | Inspect reported conversation |
| POST | /{requestId}/block | Stop conversation |
| DELETE | /{requestId} | Delete conversation messages |

Administrators cannot inspect private conversations that have not been reported for review.

## 5.12 Real Time Interfaces

| SignalR Hub | Purpose |
| --- | --- |
| /hubs/chat | Real time borrowing messages and moderation events |
| /hubs/notifications | Real time notification and unread-count updates |

Both hubs require authentication.

Borrowing chat group membership is restricted to authorized participants.

## 5.13 Database Health Endpoint

| Method | Endpoint | Purpose |
| --- | --- | --- |
| GET | /api/database-health | Database connectivity and health verification |

## 5.14 HTTP Status Codes

| Status Code | Meaning |
| --- | --- |
| 200 | Successful operation |
| 201 | Resource created |
| 204 | Successful operation without response body |
| 400 | Invalid request |
| 401 | Authentication required or invalid |
| 403 | Insufficient permissions |
| 404 | Resource not found |
| 409 | Business or concurrency conflict |
| 429 | Rate limit exceeded |
| 500 | Unexpected server error |

Application exceptions are converted into consistent error responses containing a status code, application error code, message and trace identifier.

---

# 6. Authentication and Security

## 6.1 Authentication Mechanism

Borrowly implements JWT based authentication using access tokens and refresh tokens.

The authentication process consists of:

1. The user submits authentication credentials.
2. The backend validates the credentials and account status.
3. The backend issues authentication tokens.
4. The frontend attaches the access token to protected API requests.
5. Expired access tokens can be renewed through the refresh endpoint.
6. Sessions can be revoked individually or collectively.

## 6.2 Password Security

Passwords are hashed using the ASP.NET Core Identity password hashing implementation.

The application does not store plaintext passwords.

Password recovery and password change operations are handled through dedicated application services.

## 6.3 Token Management

The authentication architecture includes:

- HS256-signed JWT access tokens.
- Cryptographically generated refresh tokens.
- Hashed refresh token storage.
- Refresh token rotation.
- Refresh token reuse detection.
- Session revocation.
- Security stamp validation.
- Token expiration.

The frontend currently stores authentication session information in localStorage.

A single-flight refresh mechanism prevents simultaneous refresh requests from incorrectly triggering token reuse detection.

LocalStorage-based token storage introduces exposure to successful cross-site scripting attacks and should be considered during production security assessment.

## 6.4 Email Verification

Users registering through the standard registration flow must verify their email address.

The verification mechanism includes:

- Six digit verification codes.
- Secure code hashing.
- Code expiration.
- Verification attempt restrictions.
- Resend cooldown.
- SMTP email delivery.

## 6.5 Google OAuth

Borrowly supports Google authentication through Google Identity Services.

The frontend retrieves the Google provider configuration from the backend.

The backend validates Google credentials before authenticating the user.

Live Google OAuth verification is recorded under BOR-160, which is marked Done.

## 6.6 Role-Based Authorization

| Role | Permissions |
| --- | --- |
| Student | Equipment management, browsing, borrowing, handover, return, notifications and borrowing chat |
| Admin | User administration, dispute management, reported chat moderation and notification broadcasting |

Borrower and equipment owner are contextual roles within borrowing operations. They are not separate global authentication roles.

## 6.7 Account Security

The backend implements mechanisms for:

- Account suspension.
- Account reactivation.
- User soft deletion.
- Failed login tracking.
- Account lockout.
- Session invalidation.
- Email verification enforcement.
- Security stamp validation.

Protected operations must reject unauthorized, suspended or otherwise ineligible accounts.

## 6.8 Real-Time Security

Real time communication is protected through:

- JWT authenticated SignalR connections.
- Borrowing participant validation.
- Active account and role validation.
- Connection closure on token expiration.
- Real time session revocation.
- Connection termination following relevant account changes.

These mechanisms prevent invalidated sessions from continuing to access real-time communication.

## 6.9 Rate Limiting

| Operation | Limit |
| --- | --- |
| Sensitive authentication operations | Configurable; documented default of 15 requests per minute |
| Chat messages | 30 per minute per user |
| Direct notifications | 10 per minute per user |
| Chat review requests | 5 per minute per user |
| Administrator broadcasts | 3 per minute per user |

Chat message rate limiting is shared across HTTP and SignalR messaging operations.

Rate limit violations return HTTP 429 or the corresponding SignalR application error.

Messaging rate limits and real-time connection tracking currently operate within the running application instance.

## 6.10 Additional Security Controls

- Server-side input validation.
- CORS origin restrictions.
- Security response headers.
- Centralized exception handling.
- Restricted administrator endpoints.
- Ownership validation.
- Environment based secret configuration.
- Protection against unauthorized chat access.
- Protection against unauthorized notification access.

HTTPS is required for production deployment. The local Development environment supports HTTP for development and Docker verification.

Final security assessment remains pending under BOR-155.

---

# 7. Business Rules and Application Workflows

## 7.1 Equipment Management Rules

- Only authorized students can create equipment listings.
- Each equipment listing belongs to one owner and one category.
- Equipment owners can manage their own listings.
- Removed listings must not be available for new borrowing requests.
- Historical borrowing records must be preserved.
- Equipment removal must respect active borrowing restrictions.
- Image management must comply with ADR-006 once implemented.

## 7.2 Borrowing Request Rules

- Students cannot request their own equipment.
- Borrowing requests must reference valid equipment.
- Requested borrowing duration must be valid.
- Only the equipment owner can approve or reject a request.
- Unauthorized users cannot modify borrowing requests.
- Multiple active borrowings for the same equipment must be prevented.
- Cancellation is restricted to eligible borrowing states.
- Completed borrowing history must be preserved.

## 7.3 Borrowing Lifecycle

```
Pending
   |
   +---- Rejected
   |
   +---- Cancelled
   |
   +---- Approved
            |
            +---- Cancelled
            |
            +---- HandedOver
                     |
                     +---- Returned
```

| Status | Description |
| --- | --- |
| Pending | Waiting for owner decision |
| Approved | Borrowing request accepted |
| Rejected | Borrowing request declined |
| Cancelled | Borrowing request cancelled |
| HandedOver | Equipment transferred to borrower |
| Returned | Borrowing process completed |

Dispute information is managed through the return record rather than being treated as an additional borrowing status.

## 7.4 Handover Workflow

1. The owner approves the borrowing request.
2. The borrower and owner independently confirm handover.
3. Both confirmations are recorded.
4. The request transitions to HandedOver after both parties confirm.
5. Equipment availability is updated consistently.

## 7.5 Return Workflow

1. The borrowing reaches the return stage.
2. The borrower and owner independently confirm the return.
3. Both confirmations are recorded.
4. The borrowing request transitions to Returned when completion conditions are satisfied.
5. Equipment becomes available for future borrowing.

## 7.6 Dispute Resolution Workflow

1. An eligible borrowing participant opens a dispute.
2. The dispute reason is recorded.
3. Administrators review the dispute.
4. An administrator records a resolution.
5. The dispute status becomes Resolved.
6. The administrator explicitly finalizes the return when required.
7. The borrowing request and equipment availability are updated consistently.

Dispute resolution and return finalization are separate operations.

## 7.7 Notification Workflow

Notifications are generated for important application events.

| Event | Recipient |
| --- | --- |
| Borrowing request created | Equipment owner |
| Borrowing request approved | Borrower |
| Borrowing request rejected | Borrower |
| Borrowing request cancelled | Equipment owner |
| Handover confirmation | Relevant borrowing participants |
| Return confirmation | Relevant borrowing participants |
| Dispute opened | Counterparty and active administrators |
| Dispute resolved or finalized | Borrower and equipment owner |
| Account role updated | Affected user |
| Account reactivated | Affected user |
| Chat message received | Other borrowing participant |
| Chat review requested | Eligible administrators |
| Chat blocked or deleted | Both borrowing participants |

Notifications are persisted in SQL Server and delivered through real-time updates.

The notification inbox and navbar unread badge synchronize when notification state changes.

## 7.8 Borrowing Chat Workflow

- A conversation is associated with a borrowing request.
- Only the borrower and equipment owner can participate.
- Messages are stored in SQL Server.
- SignalR delivers messages in real time.
- Message history remains available after page refresh.
- Reconnection restores authorized conversation access.
- New messages generate notifications.
- Message rate limits prevent excessive messaging.

## 7.9 Chat Moderation Workflow

1. A borrowing participant requests administrator review.
2. The participant provides a review reason.
3. Administrators receive a notification.
4. The reported conversation becomes available for authorized administrator inspection.
5. An administrator may block or delete the conversation.
6. Both participants receive moderation notifications.
7. Further messaging is prevented when the conversation is blocked or deleted.

Unreported conversations remain private.

## 7.10 Concurrency Management

The application uses concurrency mechanisms to protect critical operations.

These include:

- SQL Server rowversion design.
- Database transactions.
- Active borrowing uniqueness constraints as defined in the database design.
- Application-level conflict handling.
- Chat operation synchronization.
- Shared messaging rate limits.

PR #17 introduced additional synchronization for concurrent chat operations.

Remaining backend concurrency hardening must be reviewed under BOR-144 before final acceptance.

---

# 8. Testing Strategy

## 8.1 Testing Objectives

Testing verifies that Borrowly satisfies its functional requirements, protects user data, maintains consistent borrowing states and handles invalid operations correctly.

The testing strategy includes automated tests, manual acceptance tests, security verification and Docker runtime verification.

## 8.2 Testing Frameworks

| Testing Area | Framework |
| --- | --- |
| Domain Testing | xUnit |
| Application Testing | xUnit |
| Infrastructure Testing | xUnit and SQL Server |
| API Integration Testing | xUnit and ASP.NET Core testing framework |
| Frontend Testing | Vitest |
| UI Component Testing | React Testing Library |
| Browser Environment Simulation | jsdom |
| Code Quality | ESLint |
| Runtime Verification | Docker Compose and manual testing |

## 8.3 Backend Test Structure

| Test Project | Responsibility |
| --- | --- |
| Borrowly.Domain.Tests | Entity rules and state transitions |
| Borrowly.Application.Tests | Application services and business workflows |
| Borrowly.Infrastructure.Tests | Persistence, database behavior and integrity |
| Borrowly.Api.IntegrationTests | HTTP endpoints, authentication, authorization and integrated workflows |

## 8.4 Test Coverage Areas

| Module | Verification Areas |
| --- | --- |
| Registration | Valid registration, duplicate information and invalid inputs |
| Authentication | Login, password recovery and invalid credentials |
| Sessions | Token refresh, rotation, logout and revocation |
| Authorization | Student and administrator access restrictions |
| Equipment | Creation, retrieval, editing and removal |
| Borrowing | Request creation, approval, rejection and cancellation |
| Concurrency | Conflicting borrowing and database operations |
| Handover | Independent confirmation by both parties |
| Return | Return confirmation and completion |
| Disputes | Reporting, resolution and finalization |
| Notifications | Creation, retrieval, read status and access restrictions |
| Chat | Message delivery, history, privacy and moderation |
| Security | Invalid tokens, account restrictions and rate limits |

## 8.5 Latest Recorded Test Results

The following results were recorded during the PR #17 review and correction process.

| Verification | Result |
| --- | --- |
| Domain Tests | 146 passed |
| Application Tests | 10 passed |
| Infrastructure Tests | 15 passed |
| API Integration Tests — full run before additional tests | 131 passed |
| Total Backend Tests — full run | 302 passed |
| Additional Backend Regression Tests | 5 passed in targeted verification |
| Frontend Tests | 166 passed |
| Frontend Test Files | 15 |
| ESLint | Passed |
| Frontend Build | Passed |
| Real-Time Notification Manual Checks | 7/7 passed |
| Chat Reliability and Authorization Checks | 10/10 passed |
| Real-Time Security and Rate-Limit Runtime Checks | 13/13 passed |

A cumulative total of 307 distinct backend tests and 166 frontend tests have passed across the recorded runs.

This represents 473 distinct automated tests verified across multiple runs, not a single final integrated test execution.

## 8.6 Manual Acceptance Testing

Manual acceptance testing covers:

- Registration and authentication.
- Equipment management.
- Borrowing request submission.
- Owner approval and rejection.
- Borrower cancellation.
- Handover and return confirmation.
- Dispute resolution.
- Real time notifications.
- Real time borrowing chat.
- Administrator moderation.
- Account suspension and session revocation.
- Unauthorized access prevention.

## 8.7 Remaining Verification

The following testing activities remain outstanding:

- Final equipment and responsive UI acceptance — BOR-149.
- Final security and API assessment — BOR-155.
- Full Docker runtime verification — BOR-165.
- Final integrated acceptance and regression testing — BOR-174.
- Equipment image management acceptance testing, subject to implementation or approved scope exception.

Final test results must be recorded against the final integrated project commit.

---

# 9. Development and Deployment

## 9.1 Development Environment

| Component | Requirement |
| --- | --- |
| Backend SDK | .NET 10 SDK |
| Frontend Runtime | Compatible Node.js runtime |
| Database | SQL Server or SQL Server Express |
| Container Runtime | Docker Desktop / Docker Engine |
| Orchestration | Docker Compose |
| Version Control | Git |
| Source Repository | GitHub |

## 9.2 Repository Structure

```
techtalks-borrowly/
|
+-- backend/
|   +-- Borrowly.Api/
|   +-- Borrowly.Application/
|   +-- Borrowly.Domain/
|   +-- Borrowly.Infrastructure/
|
+-- frontend/
|   +-- src/
|   +-- package.json
|   +-- Dockerfile
|
+-- tests/
|   +-- Borrowly.Domain.Tests/
|   +-- Borrowly.Application.Tests/
|   +-- Borrowly.Infrastructure.Tests/
|   +-- Borrowly.Api.IntegrationTests/
|
+-- docs/
+-- docker/
+-- .github/workflows/
+-- .env.example
+-- Borrowly.slnx
+-- Docker Compose configuration
```

## 9.3 Environment Configuration

Sensitive configuration is managed through environment variables and local configuration files.

| Configuration Area | Purpose |
| --- | --- |
| SQL Server Connection String | Database connectivity |
| MSSQL_SA_PASSWORD | Docker SQL Server authentication |
| JWT_SECRET_KEY | JWT signing |
| JWT_ISSUER | Token issuer |
| JWT_AUDIENCE | Token audience |
| JWT_VERIFICATION_CODE_PEPPER | Verification code hashing configuration |
| GOOGLE_CLIENT_ID | Google authentication |
| SMTP_HOST | Email server |
| SMTP_PORT | Email server port |
| SMTP_USERNAME | Email authentication |
| SMTP_PASSWORD | Email authentication |
| SMTP_FROM_EMAIL | Sender email |
| CORS_ALLOWED_ORIGINS | Allowed frontend origins |
| VITE_API_BASE_URL | Frontend API address |

Actual secrets must not be committed to GitHub or included in project documentation.

## 9.4 Docker Compose Architecture

| Service | Responsibility | Port |
| --- | --- | --- |
| db | SQL Server 2022 database | 1433 |
| migrate | EF Core database initialization | Internal |
| backend | ASP.NET Core API | 8080 |
| frontend | React development application | 5173 |
| tests | Optional infrastructure test execution | Internal |

## 9.5 Docker Startup Sequence

```
SQL Server Container
         |
         v
Database Health Check
         |
         v
EF Core Migration Service
         |
         v
Backend API
         |
         v
Frontend Application
```

SQL Server uses a persistent Docker volume to preserve database records across container restarts.

The migration service must complete successfully before backend startup.

## 9.6 Deployment Commands

Create the local environment configuration if required:

```
if (-not (Test-Path .env)) {
    Copy-Item .env.example .env
}
```

Configure the required environment values before starting the application.

Build and start the environment:

```
docker compose up -d --build
```

Inspect container status:

```
docker compose ps -a
```

Inspect application logs:

```
docker compose logs --tail=100
```

Stop the environment:

```
docker compose down
```

Database volumes must not be deleted during normal shutdown.

## 9.7 Local Development Commands

Backend:

```
dotnet restore Borrowly.slnx
dotnet build Borrowly.slnx
dotnet run --project backend/Borrowly.Api
```

Frontend:

```
cd frontend
npm.cmd ci
npm.cmd run dev
```

Database configuration and migrations must be completed before running the backend locally.

## 9.8 Automated Verification Commands

Backend:

```
dotnet test Borrowly.slnx --configuration Release
```

SQL Server integration tests require a valid test base connection string.

Frontend:

```
cd frontend
npm.cmd test
npm.cmd run lint
npm.cmd run build
```

## 9.9 Version Control Workflow

The project uses Git and GitHub with a feature-branch workflow.

The development process consists of:

1. Create a branch for the assigned Jira work item.
2. Implement the required changes.
3. Execute relevant tests.
4. Commit the changes.
5. Push the branch.
6. Create a pull request.
7. Review implementation and test results.
8. Merge approved changes into main.

PR #17 has been merged into main.

Remaining Sprint 4 corrections must be reviewed before final integration.

## 9.10 Continuous Integration

The repository contains the following GitHub Actions workflows:

- `.github/workflows/ci.yml`
- `.github/workflows/docker-compose.yml`

These workflows support automated project verification and Docker Compose validation.

Final CI results must be checked against the final submission commit.

## 9.11 Deployment Status

Docker Compose configuration has been inspected and validated.

However, full local container startup has not yet been completed during the current verification cycle.

Repeated network interruptions during dependency downloads have prevented successful frontend image construction.

The observed npm error is ECONNRESET. The exact underlying network or proxy cause has not been established.

Full Docker runtime verification remains pending under BOR-165.

The current Docker environment is intended for development and project demonstration. Production deployment readiness has not been established.

---

# 10. Technical Risks and Mitigation

| Risk | Impact | Mitigation | Status |
| --- | --- | --- | --- |
| Concurrent borrowing requests | Conflicting active borrowings | Transactions, uniqueness constraints and concurrency handling | Final review pending |
| Incomplete image management | Equipment listings do not satisfy ADR-006 | Implement required functionality or approve scope exception | Open |
| Unauthorized resource access | Exposure of private information | JWT, role checks and ownership validation | Implemented; final assessment pending |
| Invalidated real-time sessions | Continued access after suspension | Session registry and connection revocation | Implemented and tested |
| Excessive messaging | Resource consumption and spam | Per user rate limiting | Implemented and tested |
| Concurrent chat operations | Duplicate or inconsistent conversations | Application-level synchronization | Implemented and tested |
| Docker network interruptions | Environment cannot be built | Stable network, controlled retry and dependency caching | Open |
| SMTP unavailability | Verification and recovery emails fail | Configurable SMTP and error handling | Environment dependent |
| Google authentication configuration | Google login unavailable | Provider configuration and token validation | BOR-160 Done |
| LocalStorage token exposure | Token theft following successful XSS | Input handling, security controls and future storage assessment | Residual risk |
| Multiple backend instances | In memory locks and rate limits are not shared | Distributed coordination if horizontally scaled | Future improvement |
| Notification delivery failure | Notification may not be delivered after business operation | Error handling and future durable delivery mechanism | Residual risk |
| Outdated documentation | Incorrect technical understanding | Synchronize PRD, TDD and repository documentation | In progress |
| Incomplete final regression | Undetected integration defects | Execute full suite against final integrated commit | Pending |

## 10.1 Known Technical Limitations

- Complete equipment image management is outstanding.
- Final Docker runtime verification is pending.
- Messaging synchronization and rate limiting are designed for a single application instance.
- Durable distributed notification delivery has not been implemented.
- Final production deployment configuration has not been verified.
- Exact physical database schema synchronization remains outstanding.
- Formal scope approval for additional chat functionality remains pending.

---

# 11. Development Milestones

## 11.1 Sprint Overview

| Sprint | Main Focus |
| --- | --- |
| Sprint 1 | Project foundation, architecture, database and authentication |
| Sprint 2 | Equipment management and borrowing functionality |
| Sprint 3 | Borrowing lifecycle, handover, return, disputes and integration |
| Sprint 4 | Hardening, final verification, documentation and project delivery |

The sprint descriptions summarize the development progression. Final Jira sprint reports provide the authoritative record of individual work items.

## 11.2 Sprint 4 Work Items

| Jira ID | Work Item | Responsible Member | Status |
| --- | --- | --- | --- |
| BOR-144 | Remaining Backend Concurrency Hardening | Mouhamad Hammoud | In Review |
| BOR-149 | Final Equipment and Responsive UI Acceptance | Waed Kassem | To Do |
| BOR-155 | Final Security and API Gap Assessment | Mohamad Assaad | To Do |
| BOR-160 | Live Google OAuth Verification | Mouhamad Hammoud | Done |
| BOR-165 | Full Docker Runtime Verification | Ahmad Kansour | In Progress |
| BOR-171 | Final Project Acceptance and Delivery | Ahmad Kansour | In Progress |

Statuses reflect the latest available project information and current documentation work.

## 11.3 Docker Verification Subtasks

| Jira ID | Subtask | Status |
| --- | --- | --- |
| BOR-166 | Build and Start the Complete Docker Compose Environment | In Progress — Network Blocker |
| BOR-167 | Verify Container Health and Frontend–Backend Communication | Pending |
| BOR-168 | Verify Clean Database Migration and Category Seeding in Docker | Pending |
| BOR-169 | Verify Borrowing Workflow and Database Persistence in Docker | Pending |
| BOR-170 | Resolve Runtime Issues and Finalize Deployment Instructions | Pending |

## 11.4 Final Delivery Subtasks

| Jira ID | Subtask | Status |
| --- | --- | --- |
| BOR-172 | Confirm Final MVP Scope and Equipment Image Management Requirements | Assessment Completed |
| BOR-173 | Review and Merge Sprint 4 Corrections | Partially Completed |
| BOR-174 | Perform Final Integrated Acceptance and Regression Testing | Pending |
| BOR-175 | Finalize PRD and TDD Against Actual Implementation | In Progress |
| BOR-176 | Update Final README and Verification Evidence | Pending |
| BOR-177 | Prepare Final Project Demonstration and Presentation | Pending |
| BOR-178 | Prepare Sprint 4 and Final Project Reports | Pending |
| BOR-179 | Complete Final Project Submission | Pending |

## 11.5 Completed Implementation Milestones

- Clean Architecture project structure.
- Database entities and migrations.
- User registration and authentication.
- Email verification and password recovery.
- Google authentication.
- Equipment listing management.
- Borrowing request management.
- Handover and return workflows.
- Dispute management.
- Administrator user management.
- Notification system.
- Real-time borrowing chat.
- Chat moderation.
- Messaging rate limiting.
- Real-time session revocation.
- PR #17 review, correction and integration.

---

# 12. Final Technical Review and Approval

## 12.1 Technical Review Checklist

- [x]  Technology stack identified.
- [x]  Clean Architecture structure documented.
- [x]  Current domain entities identified.
- [x]  Logical database relationships documented.
- [x]  Current API routes documented.
- [x]  Authentication architecture documented.
- [x]  Real-time communication documented.
- [x]  Borrowing lifecycle documented.
- [x]  Automated testing frameworks documented.
- [x]  Recorded test results documented.
- [x]  Docker Compose architecture documented.
- [x]  Outstanding technical risks identified.
- [ ]  Exact physical database schema verified.
- [ ]  Updated ER diagram finalized.
- [ ]  PRD requirement identifiers cross-checked.
- [ ]  Equipment image requirements resolved or formally accepted as exceptions.
- [ ]  Remaining Sprint 4 corrections reviewed and merged.
- [ ]  Full Docker runtime verification completed.
- [ ]  Final integrated regression testing completed.
- [ ]  Final documentation reviewed and approved.
- [ ]  Final project submission completed.

## 12.2 Supporting Documentation

| Document | Repository Location |
| --- | --- |
| Product Requirements Document | docs/PRD.md |
| Technical Design Document | docs/TDD.md |
| Final MVP Scope Assessment | docs/FINAL_MVP_SCOPE.md |
| Backend Architecture | docs/backend/ARCHITECTURE.md |
| Frontend Architecture | docs/frontend/ARCHITECTURE.md |
| Database Design | docs/database/DATABASE_DESIGN.md |
| Database ER Model | docs/database/ER_MODEL.png |
| Notification Documentation | docs/NOTIFICATIONS.md |
| Chat Documentation | docs/CHAT.md |
| MVP Completion Report | docs/MVP_COMPLETION_REPORT.md |
| Backend Test Report | docs/report_test_backend.md |
| Changelog | docs/CHANGELOG.md |

## 12.3 Team Review

| Team Member | Review Status |
| --- | --- |
| Ahmad Kansour — Team Leader | Updated draft prepared |
| Waed Kassem | Pending final review |
| Mouhamad Hammoud | Pending final review |
| Mohamad Assaad | Pending final review |
| TechTalks Review | Pending |

## 12.4 Final Technical Assessment

Borrowly has implemented its primary student equipment sharing workflows using a layered architecture, relational database, authenticated REST API and React frontend.

Additional capabilities, including real time notifications, borrowing chat, administrator moderation and enhanced session security, have been integrated into the project.

Recorded automated and manual verification results demonstrate successful operation of the reviewed functionality.

Final technical acceptance remains dependent on outstanding equipment image requirements, remaining Sprint 4 corrections, full Docker runtime verification, integrated regression testing and documentation approval.

## 12.5 Approval Status

**Current Status:** Updated Draft — Pending Final Technical Acceptance.

This document reflects the current implementation baseline and must be updated with the final verification results before project submission.

## Version History

| Version | Date | Description |
| --- | --- | --- |
| 1.0 | Initial design phase | Original technical design |
| 1.1 | December 12, 2026 | Updated architecture, database entities, API endpoints, authentication, notifications, chat, security, testing, Docker configuration and outstanding requirements |

**End of Technical Design Document**
