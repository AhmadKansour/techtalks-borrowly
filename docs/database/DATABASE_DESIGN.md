# Borrowly — Database Design Document

**Document Version:** 1.2  
**Document Status:** Draft — Pending Implementation and Verification  
**Project:** Borrowly  
**Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-22  
**Database Engine:** Microsoft SQL Server  
**ORM:** Entity Framework Core  
**Backend:** ASP.NET Core / .NET 10  
**Database Name:** BorrowlyDb  
**Standard Local Setup:** Docker Compose  
**ER Model:** `ER_MODEL.png`

---

## 1. Purpose

This document defines the technical database design for the Borrowly MVP.

It translates the approved Entity Relationship Model and the current business requirements into a database specification.

It is the primary reference for:

- Backend developers.
- Database implementation.
- EF Core entity configurations.
- Database migrations.
- Database integration testing.
- Data integrity.
- Future maintenance.

The implemented database schema must follow this document and the approved ER model.

Any change to the database structure must be documented and applied through an Entity Framework Core migration.

This document describes the intended database design and the verified business rules currently reflected in the implementation. A rule must not be considered fully implemented until its database or application implementation has been completed and tested.

---

## 2. Database Technology and Development Setup

| Component               | Technology            |
| ----------------------- | --------------------- |
| Database Engine         | Microsoft SQL Server  |
| Standard Local Setup    | Docker Compose        |
| Alternative Local Setup | SQL Server Express    |
| ORM                     | Entity Framework Core |
| Backend Framework       | ASP.NET Core          |
| Runtime                 | .NET 10               |
| Database Name           | BorrowlyDb            |
| Schema Management       | EF Core Migrations    |
| Primary Key Strategy    | Integer identity keys |
| Timestamp Type          | datetime2             |
| Concurrency Strategy    | SQL Server rowversion |
| Container Orchestration | Docker Compose        |

### 2.1 Standard Development Environment

Docker Compose is the standard setup for running the Borrowly development environment and its database dependencies.

The repository's `docker-compose.yml` defines the required services and their configuration.

Developers should use Docker Compose to ensure a consistent environment across different development machines.

The standard workflow is:

1. Configure environment variables using `.env.example` as a reference.
2. Create a local `.env` file if one does not already exist.
3. Start the required services using Docker Compose.
4. Apply EF Core migrations to initialize or update the database.
5. Run the backend and frontend according to the project's development instructions.

The `.env` file must not be committed to source control.

Example environment-file initialization:

```powershell
if (-not (Test-Path .env)) {
    Copy-Item .env.example .env
}
```

Start the standard environment:

```powershell
docker compose up -d
```

Stop the environment:

```powershell
docker compose down
```

These commands describe the standard workflow. Actual service names, ports, environment variables, health checks, and migration execution must follow the repository's Docker Compose configuration.

SQL Server Express may be used as an alternative local database instance when Docker is unavailable or when a developer explicitly chooses that setup.

The database engine and schema must remain compatible with SQL Server regardless of the local execution method.

---

## 3. Database Design Principles

The database must follow these principles:

1. Referential integrity must be enforced using foreign keys.
2. Required fields must use NOT NULL constraints.
3. Unique fields must use unique constraints or indexes.
4. Business-critical rules must be enforced on the server side.
5. Sensitive user information must be handled securely.
6. Database schema changes must be tracked through EF Core migrations.
7. Historical records must not be removed unintentionally.
8. Concurrency must be considered when multiple users update the same record.
9. Database entities and relationships must follow the approved ER model.
10. Business rules must not be implemented through duplicated or inconsistent logic.
11. Authorization must be enforced by the backend, not trusted to the frontend.
12. Database constraints must provide a final protection against invalid data.
13. Database operations involving multiple related entities must use appropriate transactional handling.
14. Docker Compose must provide the standard reproducible local development environment.

---

## 4. Entity Overview

The approved ER model contains seven core tables:

| No. | Table             | Purpose                                       |
| --: | ----------------- | --------------------------------------------- |
|   1 | USER              | Stores students and administrators            |
|   2 | CATEGORY          | Stores equipment categories                   |
|   3 | EQUIPMENT         | Stores equipment listings                     |
|   4 | BORROWING_REQUEST | Stores borrowing requests and their lifecycle |
|   5 | HANDOVER_RECORD   | Stores handover confirmations                 |
|   6 | RETURN_RECORD     | Stores return confirmations and disputes      |
|   7 | EQUIPMENT_IMAGE   | Stores equipment image references             |

Table names will be mapped explicitly in EF Core. The project may use PascalCase class names while preserving the agreed database table names.

---

## 5. Table Specifications

### 5.1 USER

**Purpose:** Stores registered students and administrators.

| Column            | SQL Type      | Nullable | Constraints           |
| ----------------- | ------------- | -------- | --------------------- |
| UserId            | int           | No       | Primary Key, Identity |
| FullName          | nvarchar(100) | No       | Required              |
| Email             | nvarchar(254) | No       | Required, Unique      |
| PasswordHash      | nvarchar(255) | No       | Required              |
| PhoneNumber       | nvarchar(30)  | No       | Required, Unique      |
| Role              | nvarchar(20)  | No       | Student / Admin       |
| IsSuspended       | bit           | No       | Required              |
| SuspensionReason  | nvarchar(300) | Yes      | Optional              |
| SuspendedAt       | datetime2     | Yes      | Optional              |
| SuspendedByUserId | int           | Yes      | Self-referencing FK   |
| CreatedAt         | datetime2     | No       | Required              |
| UpdatedAt         | datetime2     | Yes      | Optional              |

**Business rules:**

- FullName is required and cannot exceed 100 characters.
- Email is required, normalized before storage, and unique.
- PasswordHash stores a password hash, never a plaintext password.
- PhoneNumber is mandatory.
- PhoneNumber must be unique after normalization.
- Role is restricted to Student or Admin.
- SuspendedByUserId references USER.UserId.
- Only an authorized administrator may suspend another user.
- An administrator cannot suspend themselves or another administrator under the approved MVP policy.
- Reactivation clears the current suspension fields.
- Historical borrowing and equipment records must remain associated with their original users.

**Normalization policy currently used by Domain:**

- Email is trimmed and converted to lowercase.
- Phone numbers currently have non-digit characters removed.
- The current phone validation requires between 7 and 15 digits.

**Important:** The phone normalization policy is provisional. The project must decide whether to adopt a complete international E.164 normalization strategy before production use.

**Indexes:**

- Primary key on UserId.
- Unique index on Email.
- Unique index on PhoneNumber.
- Index on Role or IsSuspended only if supported by actual query patterns.

---

### 5.2 CATEGORY

**Purpose:** Stores equipment categories.

| Column     | SQL Type     | Nullable | Constraints           |
| ---------- | ------------ | -------- | --------------------- |
| CategoryId | int          | No       | Primary Key, Identity |
| Name       | nvarchar(60) | No       | Required, Unique      |

**Business rules:**

- Category names are required.
- Category names cannot exceed 60 characters.
- Category names must be unique.
- An equipment item belongs to one category.
- A category can contain multiple equipment listings.
- A category referenced by existing equipment must not be physically deleted without an explicit data-management decision.

The application inserts missing default category names during database initialization. See [Category Seeding](CATEGORY_SEEDING.md) for the defaults, lifecycle and verification queries.

**Collation decision:**

Case-insensitive uniqueness must be verified against the selected SQL Server collation.

For example, a case-insensitive collation may treat `Camera` and `camera` as equal.

The final collation and uniqueness behavior must be tested before the initial migration is accepted.

---

### 5.3 EQUIPMENT

**Purpose:** Stores equipment listings created by users.

| Column             | SQL Type       | Nullable | Constraints              |
| ------------------ | -------------- | -------- | ------------------------ |
| EquipmentId        | int            | No       | Primary Key, Identity    |
| OwnerId            | int            | No       | FK → USER.UserId         |
| CategoryId         | int            | No       | FK → CATEGORY.CategoryId |
| Title              | nvarchar(120)  | No       | Required                 |
| Description        | nvarchar(2000) | No       | Required                 |
| AvailabilityStatus | nvarchar(20)   | No       | Available / OnLoan       |
| IsRemoved          | bit            | No       | Required                 |
| RemovedByUserId    | int            | Yes      | FK → USER.UserId         |
| RemovedAt          | datetime2      | Yes      | Optional                 |
| RemovalReason      | nvarchar(300)  | Yes      | Optional                 |
| CreatedAt          | datetime2      | No       | Required                 |
| UpdatedAt          | datetime2      | Yes      | Optional                 |
| RowVersion         | rowversion     | No       | Concurrency Token        |

**Relationships:**

- OwnerId references USER.UserId.
- CategoryId references CATEGORY.CategoryId.
- RemovedByUserId references USER.UserId.

**Business rules:**

- Every equipment listing has one owner.
- Every equipment listing belongs to one category.
- Title is required and cannot exceed 120 characters.
- Description cannot exceed 2000 characters.
- Only the listing owner or an authorized administrator can remove a listing.
- Removed listings use soft deletion.
- RemovedByUserId records the user who performed the removal.
- RemovedAt records the removal timestamp.
- RemovalReason records the reason for removal.
- A listing is created directly; the MVP does not use a Draft state.
- A listing must have at least one image when it is created.
- A listing can have no more than four images.
- Removing a listing must not automatically delete its borrowing history.
- Removing equipment must not automatically cancel an active borrowing request.
- Existing handover and return records must remain available.
- RowVersion protects against conflicting concurrent updates.

**Equipment removal rules:**

The removal policy distinguishes between an equipment owner and an authorized administrator.

| Actor            | Equipment state | Removal allowed |
| ---------------- | --------------- | --------------- |
| Owner            | Available       | Yes             |
| Owner            | OnLoan          | No              |
| Authorized Admin | Available       | Yes             |
| Authorized Admin | OnLoan          | Yes             |

The owner cannot remove equipment while it is on loan.

An authorized administrator may override this restriction and soft-remove equipment even when it is currently on loan.

Administrator removal must:

- Record the administrator's user ID in RemovedByUserId.
- Record the removal timestamp.
- Record the removal reason.
- Set IsRemoved to true.
- Preserve the equipment record.
- Preserve borrowing request history.
- Preserve handover and return records.
- Avoid automatically cancelling or completing an active borrowing request.
- Avoid automatically changing the physical borrowing state solely because the listing was removed.

The Domain implementation provides separate owner-removal and administrator-removal operations. The Application layer must verify the administrator's authorization before invoking the administrative operation.

**Important distinction:**

AvailabilityStatus represents the equipment borrowing state. It does not represent the owner's account status or whether the listing is publicly visible.

The system must consider the owner's suspension status when deciding whether equipment can be shown as available or requested.

The exact policy for suspended owners is still an open decision.

---

### 5.4 BORROWING_REQUEST

**Purpose:** Stores requests submitted by students to borrow equipment.

| Column                | SQL Type     | Nullable | Constraints                 |
| --------------------- | ------------ | -------- | --------------------------- |
| RequestId             | int          | No       | Primary Key, Identity       |
| EquipmentId           | int          | No       | FK → EQUIPMENT.EquipmentId  |
| BorrowerId            | int          | No       | FK → USER.UserId            |
| Status                | nvarchar(20) | No       | Required                    |
| RequestedDurationDays | int          | No       | Greater than zero           |
| ApprovedDurationDays  | int          | Yes      | Optional, greater than zero |
| RequestedAt           | datetime2    | No       | Required                    |
| DecidedAt             | datetime2    | Yes      | Optional                    |
| CancelledAt           | datetime2    | Yes      | Optional                    |
| RowVersion            | rowversion   | No       | Concurrency Token           |

**Allowed statuses:**

- Pending
- Approved
- Rejected
- Cancelled
- HandedOver
- Returned

**Status lifecycle:**

```text
Pending
 ├── Approved
 │     ├── Cancelled
 │     └── HandedOver
 │             └── Returned
 │
 ├── Rejected
 │
 └── Cancelled
```

**Business rules:**

- A borrowing request belongs to one equipment listing.
- A borrowing request belongs to one borrower.
- A borrower cannot request their own equipment.
- Only the equipment owner can approve or reject a request.
- A request can be cancelled while Pending or Approved.
- A request cannot be cancelled after handover.
- A request cannot be cancelled after rejection, return, or previous cancellation.
- CancelledAt records the cancellation timestamp.
- A suspended borrower cannot create new borrowing requests.
- A removed equipment listing cannot receive new borrowing requests.
- RequestedDurationDays must be greater than zero.
- ApprovedDurationDays is null until a request is approved.
- When provided, ApprovedDurationDays must be greater than zero.
- Historical requests must remain available even if the equipment listing is removed.
- An administrator removing equipment must not automatically cancel an active request.
- RowVersion protects against concurrent status updates.

**Cancellation rules:**

The Domain method `Cancel()` allows cancellation only when the request status is:

- Pending
- Approved

Cancellation is rejected when the request status is:

- Rejected
- Cancelled
- HandedOver
- Returned

Cancellation must record CancelledAt and change the request status to Cancelled.

An Approved request that is cancelled must no longer count as an active borrowing or active reservation.

The Application layer must ensure that any separate reservation or equipment-availability state is updated consistently when an approved request is cancelled.

The equipment must not be marked Available if another active borrowing still exists or if the equipment is physically on loan.

**Active borrowing definition:**

For the MVP, an active borrowing is represented by either:

- Approved
- HandedOver

The database must prevent more than one active borrowing for the same equipment item.

**Important:** Authorization and cross-table checks such as borrower ownership and owner approval must be enforced by the Application layer. A simple CHECK constraint cannot validate all of these relationships.

---

### 5.5 HANDOVER_RECORD

**Purpose:** Stores handover confirmation details.

| Column              | SQL Type  | Nullable | Constraints                                      |
| ------------------- | --------- | -------- | ------------------------------------------------ |
| RequestId           | int       | No       | Primary Key and FK → BORROWING_REQUEST.RequestId |
| BorrowerConfirmedAt | datetime2 | Yes      | Optional                                         |
| OwnerConfirmedAt    | datetime2 | Yes      | Optional                                         |
| CompletedAt         | datetime2 | Yes      | Optional                                         |

**Relationship:**

One BorrowingRequest can have zero or one HandoverRecord.

**Business rules:**

- A handover record belongs to one borrowing request.
- A borrowing request can have at most one handover record.
- The request must be Approved before handover confirmation begins.
- Both parties must confirm the handover before completion.
- CompletedAt represents the completed handover timestamp.
- After successful handover, the borrowing request changes to HandedOver.
- Historical handover information must be preserved.

**Consistency requirements:**

- CompletedAt must not be set until both confirmation timestamps exist.
- The Application layer must update the handover record and borrowing request consistently.
- The operation must be transactional.
- Equipment availability must be updated consistently with the completed handover.

---

### 5.6 RETURN_RECORD

**Purpose:** Stores return confirmation details, dispute information, administrator resolution, and administrator finalization information.

| Column              | SQL Type       | Nullable | Constraints                                      |
| ------------------- | -------------- | -------- | ------------------------------------------------ |
| RequestId           | int            | No       | Primary Key and FK → BORROWING_REQUEST.RequestId |
| BorrowerConfirmedAt | datetime2      | Yes      | Optional                                         |
| OwnerConfirmedAt    | datetime2      | Yes      | Optional                                         |
| CompletedAt         | datetime2      | Yes      | Optional                                         |
| DisputeStatus       | nvarchar(20)   | No       | None / Open / Resolved                           |
| DisputeReason       | nvarchar(500)  | Yes      | Maximum 500 characters                           |
| ResolvedByAdminId   | int            | Yes      | FK → USER.UserId                                 |
| ResolutionNote      | nvarchar(1000) | Yes      | Maximum 1,000 characters                         |
| ResolvedAt          | datetime2      | Yes      | Optional                                         |
| FinalizedByAdminId  | int            | Yes      | FK → USER.UserId                                 |

**Allowed dispute statuses:**

| Status   | Description                                        |
| -------- | -------------------------------------------------- |
| None     | No dispute exists                                  |
| Open     | A dispute exists and requires administrator review |
| Resolved | An administrator has resolved the dispute          |

**Business rules:**

- A return record belongs to one borrowing request.
- A borrowing request can have at most one return record.
- Both parties should confirm the return.
- CompletedAt represents the completed return timestamp.
- A return record is created when the return process begins.
- If both parties confirm the return, the return process can be completed.
- If a disagreement occurs, a dispute must be recorded.
- An open dispute requires administrator intervention.
- Only an authorized administrator may resolve a dispute.
- ResolvedByAdminId references the administrator who resolved the dispute.
- ResolutionNote stores the administrator's explanation and decision.
- ResolvedAt records when the dispute was resolved.
- DisputeReason records the disagreement reason.
- DisputeReason cannot exceed 500 characters.
- ResolutionNote cannot exceed 1,000 characters.
- The system must preserve both parties' original confirmation timestamps.
- Resolving a dispute must not delete or overwrite original confirmation information.
- The return process must not be considered completed merely because a dispute was opened.
- The administrator's resolution must be reflected consistently in the return and borrowing records.
- FinalizedByAdminId records the administrator who explicitly finalized the return.
- FinalizedByAdminId remains null when both parties complete the return normally.

**Dispute consistency rules:**

The database should enforce the following basic consistency conditions where practical:

- DisputeStatus = None: no resolution administrator or resolution timestamp.
- DisputeStatus = Open: DisputeReason is required and resolution fields are null.
- DisputeStatus = Resolved: ResolvedByAdminId, ResolutionNote, and ResolvedAt are required.

The Application layer must additionally verify that the referenced resolving user has the Admin role.

**Return dispute workflow:**

```text
Return Process Starts
        |
        v
Confirmation Process
        |
        +---------------------------+
        |                           |
        v                           v
Both Confirm                  Disagreement
        |                           |
        v                           v
Return Completed          DisputeStatus = Open
        |                           |
        v                           v
Request = Returned          Admin Reviews Case
                                    |
                                    v
                              Admin Resolves
                                    |
                                    v
                     Store Decision and Explanation
                                    |
                                    v
                         DisputeStatus = Resolved
                                    |
                                    v
                       Explicit Admin Finalization
                                    |
                                    v
                    CompletedAt and FinalizedByAdminId
                                    |
                                    v
                          Request = Returned
```

**Administrator dispute resolution and finalization policy:**

Resolving a dispute and completing a return are two separate operations.

`ResolveDispute()`:

- Is allowed only for an open dispute.
- Requires an authorized administrator.
- Requires a non-empty resolution note.
- Stores ResolvedByAdminId, ResolutionNote, and ResolvedAt.
- Changes DisputeStatus to Resolved.
- Does not automatically complete the return.

`FinalizeReturnByAdmin()`:

- Is allowed only for an authorized administrator.
- Requires DisputeStatus to be Resolved.
- Must reject an already completed return.
- Sets FinalizedByAdminId.
- Sets CompletedAt.
- Allows administrative finalization even if one or both parties have not confirmed the return.

Administrator finalization must preserve all existing confirmation timestamps and dispute information.

After completion, additional party confirmations and further dispute actions must be rejected.

The Application layer must update the borrowing request to Returned and the equipment availability to Available consistently with the finalization operation.

These related changes must be saved in one appropriate transaction.

The database foreign key verifies that FinalizedByAdminId references an existing user. It does not verify the user's Admin role. That authorization check belongs in the Application layer and Domain business logic.

---

### 5.7 EQUIPMENT_IMAGE

**Purpose:** Stores image references associated with equipment listings.

| Column       | SQL Type      | Nullable | Constraints                |
| ------------ | ------------- | -------- | -------------------------- |
| ImageId      | int           | No       | Primary Key, Identity      |
| EquipmentId  | int           | No       | FK → EQUIPMENT.EquipmentId |
| ImageUrl     | nvarchar(500) | No       | Required                   |
| DisplayOrder | int           | No       | Required, >= 0             |
| UploadedAt   | datetime2     | No       | Required                   |

**Business rules:**

- Each image belongs to one equipment listing.
- Image files are stored outside the relational database.
- The database stores the image URL or storage path.
- Multiple images can belong to one equipment listing.
- Each equipment listing must have at least one image.
- Each equipment listing can have a maximum of four images.
- An equipment listing cannot be created without at least one image.
- An image cannot be removed if doing so would leave the listing without any images.
- DisplayOrder must not be negative.
- The backend must enforce the maximum of four images transactionally.
- Concurrent uploads must not allow more than four images to be associated with the same listing.

**Image count policy:**

| Rule                         |         Value |
| ---------------------------- | ------------: |
| Minimum images per equipment |             1 |
| Maximum images per equipment |             4 |
| Draft listings               | Not supported |
| Image required at creation   |           Yes |

**Important implementation note:**

A normal SQL CHECK constraint cannot enforce a minimum or maximum number of related rows.

The Application layer must enforce these limits using transactional logic and appropriate concurrency protection.

---

## 6. Relationships

| Parent            | Child             | Relationship       | Description                                               |
| ----------------- | ----------------- | ------------------ | --------------------------------------------------------- |
| USER              | EQUIPMENT         | One-to-Many        | A user can own multiple equipment listings                |
| USER              | BORROWING_REQUEST | One-to-Many        | A user can submit multiple borrowing requests             |
| USER              | USER              | Self-referencing   | A user can reference the administrator who suspended them |
| CATEGORY          | EQUIPMENT         | One-to-Many        | A category can contain multiple equipment listings        |
| EQUIPMENT         | BORROWING_REQUEST | One-to-Many        | Equipment can have multiple historical requests           |
| EQUIPMENT         | EQUIPMENT_IMAGE   | One-to-Many        | Equipment can have multiple images                        |
| BORROWING_REQUEST | HANDOVER_RECORD   | One-to-Zero-or-One | A request can have at most one handover record            |
| BORROWING_REQUEST | RETURN_RECORD     | One-to-Zero-or-One | A request can have at most one return record              |
| USER              | EQUIPMENT         | One-to-Many        | A user can remove multiple equipment listings             |
| USER              | RETURN_RECORD     | One-to-Many        | An administrator can resolve multiple disputes            |
| USER              | RETURN_RECORD     | One-to-Many        | An administrator can finalize multiple returns            |

### Foreign key relationships

- EQUIPMENT.OwnerId → USER.UserId
- EQUIPMENT.CategoryId → CATEGORY.CategoryId
- EQUIPMENT.RemovedByUserId → USER.UserId
- BORROWING_REQUEST.EquipmentId → EQUIPMENT.EquipmentId
- BORROWING_REQUEST.BorrowerId → USER.UserId
- HANDOVER_RECORD.RequestId → BORROWING_REQUEST.RequestId
- RETURN_RECORD.RequestId → BORROWING_REQUEST.RequestId
- RETURN_RECORD.ResolvedByAdminId → USER.UserId
- RETURN_RECORD.FinalizedByAdminId → USER.UserId
- EQUIPMENT_IMAGE.EquipmentId → EQUIPMENT.EquipmentId
- USER.SuspendedByUserId → USER.UserId

All foreign keys must reference valid records.

---

## 7. Database Constraints and Indexes

### 7.1 Primary Keys

Every entity table must have a primary key.

The HANDOVER_RECORD and RETURN_RECORD tables use RequestId as both their primary key and foreign key.

This enforces a maximum of one record of each type per borrowing request.

### 7.2 Unique Constraints

The following unique constraints must be implemented:

- USER.Email
- USER.PhoneNumber
- CATEGORY.Name, subject to the final collation decision
- HANDOVER_RECORD.RequestId through its primary key
- RETURN_RECORD.RequestId through its primary key

### 7.3 Check Constraints

Recommended SQL CHECK constraints:

**USER**

- Role must be Student or Admin.

**EQUIPMENT**

- AvailabilityStatus must be Available or OnLoan.

**BORROWING_REQUEST**

- Status must be one of Pending, Approved, Rejected, Cancelled, HandedOver, Returned.
- RequestedDurationDays must be greater than zero.
- ApprovedDurationDays must be null or greater than zero.

**RETURN_RECORD**

- DisputeStatus must be None, Open, or Resolved.
- DisputeReason must be null or no longer than 500 characters.
- ResolutionNote must be null or no longer than 1,000 characters.
- Dispute consistency fields must follow the rules in Section 5.6.

**EQUIPMENT_IMAGE**

- DisplayOrder must be greater than or equal to zero.

Cross-table rules and authorization must be enforced by the Application layer.

### 7.4 Filtered Unique Index — Active Borrowing

The system must prevent multiple active borrowing requests for the same equipment.

Active statuses:

- Approved
- HandedOver

The intended SQL Server filtered unique index is:

```sql
CREATE UNIQUE INDEX UX_BorrowingRequest_Equipment_Active
ON BORROWING_REQUEST (EquipmentId)
WHERE Status IN (N'Approved', N'HandedOver');
```

This index allows multiple historical requests for the same equipment, provided that no more than one request is in an active status at a time.

The index must be implemented through EF Core configuration and migrations.

The Application layer must handle unique-index violations gracefully when concurrent requests are processed.

**Important implementation verification:**

The actual EF Core model and generated migration must be inspected to confirm:

- The index is unique.
- EquipmentId is the indexed column.
- The filter includes exactly Approved and HandedOver.
- The database migration creates the expected SQL Server filtered index.

The index must not be described as protecting Pending requests unless the actual filter is changed accordingly.

### 7.5 Recommended Supporting Indexes

Indexes should support actual query patterns.

Initial candidates:

- EQUIPMENT.OwnerId
- EQUIPMENT.CategoryId
- EQUIPMENT.AvailabilityStatus
- BORROWING_REQUEST.BorrowerId
- BORROWING_REQUEST.EquipmentId
- BORROWING_REQUEST.Status
- EQUIPMENT_IMAGE.EquipmentId
- RETURN_RECORD.ResolvedByAdminId
- RETURN_RECORD.FinalizedByAdminId
- RETURN_RECORD.DisputeStatus

Avoid creating unnecessary indexes without considering write overhead and query requirements.

### 7.6 RowVersion Mapping

The RowVersion properties on EQUIPMENT and BORROWING_REQUEST must map to SQL Server's native `rowversion` column type.

The properties must be configured as concurrency tokens through EF Core.

A rowversion value is generated and updated by SQL Server whenever its associated row is updated.

It is not a normal application-generated timestamp and must not be manually assigned by application code.

---

## 8. Delete Behavior and Historical Data

The database must preserve historical borrowing information.

Initial delete behavior:

| Relationship                                | Recommended Behavior             |
| ------------------------------------------- | -------------------------------- |
| USER → EQUIPMENT                            | Restrict physical deletion       |
| USER → BORROWING_REQUEST                    | Restrict physical deletion       |
| CATEGORY → EQUIPMENT                        | Restrict physical deletion       |
| EQUIPMENT → BORROWING_REQUEST               | Restrict physical deletion       |
| EQUIPMENT → EQUIPMENT_IMAGE                 | Explicitly manage image deletion |
| BORROWING_REQUEST → HANDOVER_RECORD         | Restrict physical deletion       |
| BORROWING_REQUEST → RETURN_RECORD           | Restrict physical deletion       |
| USER → USER suspension reference            | SetNull when permitted           |
| USER → RETURN_RECORD resolution reference   | Restrict physical deletion       |
| USER → RETURN_RECORD finalization reference | Restrict physical deletion       |
| USER → EQUIPMENT removal reference          | Restrict physical deletion       |

**General rules:**

- Business records should be retained rather than physically deleted.
- Equipment uses soft deletion.
- Removing equipment must not delete its historical borrowing records.
- Removing equipment during an active borrowing must not cancel that borrowing.
- Handover and return records must remain available for historical tracking.
- Administrator actions must preserve relevant historical information.
- User records referenced by historical transactions must not be physically deleted without a defined retention policy.
- An administrator's removal of equipment must not be confused with the physical return of borrowed equipment.

All EF Core delete behaviors must be configured explicitly. Do not rely on provider defaults.

---

## 9. Data Integrity and Concurrency

### 9.1 RowVersion

The following tables use SQL Server rowversion:

- EQUIPMENT
- BORROWING_REQUEST

Purpose:

- Detect concurrent updates.
- Prevent accidental overwriting of another user's changes.
- Support optimistic concurrency control.
- Reduce the risk of conflicting borrowing status changes.

**Implementation requirements:**

- RowVersion must use the SQL Server `rowversion` column type.
- EF Core must configure the property as a concurrency token.
- SQL Server generates the value automatically.
- Application code must not generate or manually update the RowVersion value.
- EF Core must include the original RowVersion in update and delete concurrency checks.
- A conflicting update must result in a concurrency exception.
- The Application layer must handle concurrency conflicts and return a controlled response to the client.

A rowversion value is a database-generated binary version marker. It is not a date or time value.

### 9.2 Transactional Operations

The following operations require appropriate transaction handling:

- Creating equipment with its required image.
- Adding equipment images while respecting the maximum of four.
- Removing an image while respecting the minimum of one.
- Approving borrowing requests.
- Preventing multiple active borrowings for the same equipment.
- Cancelling an approved borrowing request and releasing its active reservation.
- Completing a handover.
- Completing a return.
- Resolving a return dispute.
- Finalizing a disputed return administratively.
- Updating equipment availability consistently with borrowing status.

The Application layer must ensure that related database changes are committed together or rolled back together when an operation fails.

### 9.3 Timestamps

The system uses datetime2 for timestamps.

All application timestamps must follow a consistent UTC policy.

The backend must generate authoritative timestamps.

The application must not trust client-provided timestamps for security-sensitive operations.

---

## 10. Security Considerations

- Passwords must never be stored in plaintext.
- PasswordHash must be generated using an appropriate password-hashing mechanism.
- Sensitive connection strings must not be committed.
- User permissions must be enforced in the backend.
- Database constraints must protect important data relationships.
- Soft-deleted equipment must not appear in normal public listings.
- Administrative actions must preserve audit information.
- Only authorized administrators may resolve return disputes.
- Only authorized administrators may finalize disputed returns.
- Only authorized administrators may perform administrative equipment removal.
- Users must not modify another user's records without authorization.
- Email addresses and phone numbers must be validated and normalized before storage.
- Database credentials must follow least-privilege principles.
- Environment variables and local secrets must be kept outside source control.
- Docker Compose configuration must not expose production credentials or secrets.

---

## 11. EF Core Implementation Strategy

The database schema will be managed through Entity Framework Core.

Implementation responsibilities:

1. Domain entities define business concepts and domain invariants.
2. Infrastructure defines EF Core entity configurations.
3. BorrowlyDbContext manages persistence.
4. Migrations track database schema changes.
5. Integration tests verify actual SQL Server behavior.

Use separate `IEntityTypeConfiguration<TEntity>` classes instead of placing all mapping configuration inside BorrowlyDbContext.

**Expected implementation practices:**

- Use Fluent API for entity mapping.
- Configure primary keys and foreign keys explicitly.
- Configure delete behaviors explicitly.
- Configure unique indexes and check constraints.
- Configure RowVersion for SQL Server concurrency.
- Configure the active-borrowing filtered unique index.
- Configure FinalizedByAdminId as a nullable foreign key to USER.UserId.
- Keep database configuration separate from domain entities where appropriate.
- Use migrations for all schema changes.
- Test migrations against SQL Server.
- Avoid unnecessary duplication of business rules.
- Do not maintain a second competing set of table-creation SQL scripts.
- Keep Docker Compose configuration aligned with the actual database and application requirements.

**Migration policy:**

- Existing migrations must not be modified after they have been applied to shared environments.
- New schema changes must be introduced through new migrations.
- Migration files and the EF Core model snapshot must remain synchronized.
- Migrations must be reviewed before being applied to the database.
- Both migration application and rollback behavior must be tested where practical.

---

## 12. Confirmed Decisions and Open Decisions

### 12.1 Confirmed Requirements

| Decision                                                   | Value                            |
| ---------------------------------------------------------- | -------------------------------- |
| PhoneNumber required                                       | Yes                              |
| PhoneNumber unique                                         | Yes, after normalization         |
| Email unique                                               | Yes                              |
| Minimum equipment images                                   | 1                                |
| Maximum equipment images                                   | 4                                |
| Image required at equipment creation                       | Yes                              |
| Draft equipment listings                                   | Not supported                    |
| Administrator can remove equipment during active borrowing | Yes                              |
| Owner can remove equipment during active borrowing         | No                               |
| Equipment removal behavior                                 | Soft deletion                    |
| Pending request cancellation                               | Allowed                          |
| Approved request cancellation                              | Allowed before handover          |
| Cancellation after handover                                | Not allowed                      |
| Return disagreement resolution                             | Administrator resolves dispute   |
| Dispute information                                        | Stored in RETURN_RECORD          |
| Dispute reason maximum length                              | 500 characters                   |
| Resolution note maximum length                             | 1,000 characters                 |
| Dispute resolution administrator                           | ResolvedByAdminId                |
| Administrator finalization administrator                   | FinalizedByAdminId               |
| Administrator finalization                                 | Allowed after dispute resolution |
| Active borrowing statuses                                  | Approved and HandedOver          |
| Database schema management                                 | EF Core Migrations               |
| Standard local setup                                       | Docker Compose                   |
| Concurrency strategy                                       | SQL Server rowversion            |

### 12.2 Open Decisions

The following decisions still require confirmation:

1. **Suspended equipment owner:** Should all equipment owned by a suspended user become unavailable to new borrowers? Existing active borrowings should remain intact.
2. **Rejected or cancelled requests:** Should a borrower be allowed to submit another request for the same equipment after rejection or cancellation?
3. **Category uniqueness:** Should category names be unique case-insensitively?
4. **Data retention:** What is the retention policy for suspended users, removed equipment, and historical borrowing records?
5. **Return dispute outcome:** Should the database store a structured resolution outcome in addition to the administrator's resolution note?
6. **Phone normalization:** Should the system use international E.164 normalization?
7. **Dispute timing:** At which point in the return workflow may a dispute be opened?

These decisions must be recorded before implementing the related application rules.

### 12.3 Implementation Alignment and Verification Items

The following items must be verified against the actual implementation before this document is considered fully aligned:

- The `ReturnRecord` Domain validation must enforce a maximum of 500 characters for DisputeReason and 1,000 characters for ResolutionNote.
- The RETURN_RECORD EF Core configuration must enforce the matching maximum lengths and appropriate check constraints.
- The administrator finalization field `FinalizedByAdminId` must be mapped as a nullable foreign key to USER.UserId.
- The `AddAdminReturnFinalization` migration must add the nullable column, index, and foreign key with Restrict delete behavior.
- Owner equipment removal must reject equipment currently OnLoan.
- Authorized administrator removal must allow soft removal even when equipment is OnLoan.
- Administrator authorization must be verified in the Application/API layer.
- Approved request cancellation must release the active reservation consistently.
- Cancellation must not be allowed after handover.
- Equipment availability must be updated consistently with handover and return operations.
- Administrative return finalization must update ReturnRecord, BorrowingRequest, and Equipment consistently in one transaction.
- RowVersion properties must be configured as SQL Server rowversion concurrency tokens in EF Core.
- The active-borrowing filtered unique index must be verified in EF Core configuration and generated migrations.
- Equipment image count must be enforced transactionally.
- Cross-entity authorization rules must be handled by Application services.
- Docker Compose configuration, database environment variables, and migration workflow must be tested.

A successful Domain unit-test run does not, by itself, prove that EF Core mappings, migrations, SQL Server constraints, or Application transactions are correct. These require database integration testing.

---

## 13. Scope

This document defines the Borrowly MVP database design.

The current Database Foundation phase includes:

- DbContext implementation.
- EF Core entity configurations.
- Relationship configuration.
- Database constraints and indexes.
- Concurrency mapping.
- Initial migration.
- Subsequent schema migrations.
- SQL Server schema verification.
- Database integration tests.
- Docker Compose database environment.

It does not itself implement:

- API endpoints.
- Authentication workflows.
- Frontend functionality.
- Production deployment.

These will be handled in separate development phases.

---

## 14. Change History

| Version | Date       | Author          | Description                                                                                                                                                                                                                                                    | Status |
| ------- | ---------- | --------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------ |
| 1.0     | 2026-11-19 | Mohamed Hammoud | Initial database design based on the approved ER model.                                                                                                                                                                                                        | Draft  |
| 1.1     | 2026-11-19 | Mohamed Hammoud | Added unique phone number, return dispute resolution fields, administrator resolution relationship, equipment image limits, direct equipment creation, and administrator removal during active borrowing.                                                      | Draft  |
| 1.2     | 2026-11-22 | Mohamed Hammoud | Updated Docker Compose as the standard local setup, corrected dispute field limits, clarified cancellation and administrator removal policies, documented administrator return finalization, and clarified RowVersion and active-borrowing index requirements. | Draft  |

---

**End of Document**
