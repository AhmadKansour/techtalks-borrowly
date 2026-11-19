# Borrowly — Database Design Document

**Document Version:** 1.1  
**Document Status:** Draft — Pending Implementation and Verification  
**Project:** Borrowly  
**Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-19  
**Database Engine:** Microsoft SQL Server  
**ORM:** Entity Framework Core  
**Backend:** ASP.NET Core / .NET 10  
**Database Name:** BorrowlyDb  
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

This document describes the intended database design. A rule must not be considered implemented until its database or application implementation has been completed and tested.

---

## 2. Database Technology

| Component | Technology |
|---|---|
| Database Engine | Microsoft SQL Server |
| Local Development Instance | SQL Server Express |
| ORM | Entity Framework Core |
| Backend Framework | ASP.NET Core |
| Runtime | .NET 10 |
| Database Name | BorrowlyDb |
| Schema Management | EF Core Migrations |
| Primary Key Strategy | Integer identity keys |
| Timestamp Type | datetime2 |
| Concurrency Strategy | SQL Server rowversion |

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

---

## 4. Entity Overview

The approved ER model contains seven core tables:

| No. | Table | Purpose |
|---:|---|---|
| 1 | USER | Stores students and administrators |
| 2 | CATEGORY | Stores equipment categories |
| 3 | EQUIPMENT | Stores equipment listings |
| 4 | BORROWING_REQUEST | Stores borrowing requests and their lifecycle |
| 5 | HANDOVER_RECORD | Stores handover confirmations |
| 6 | RETURN_RECORD | Stores return confirmations and disputes |
| 7 | EQUIPMENT_IMAGE | Stores equipment image references |

Table names will be mapped explicitly in EF Core. The project may use PascalCase class names while preserving the agreed database table names.

---

## 5. Table Specifications

### 5.1 USER

**Purpose:** Stores registered students and administrators.

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| UserId | int | No | Primary Key, Identity |
| FullName | nvarchar(100) | No | Required |
| Email | nvarchar(254) | No | Required, Unique |
| PasswordHash | nvarchar(255) | No | Required |
| PhoneNumber | nvarchar(30) | No | Required, Unique |
| Role | nvarchar(20) | No | Student / Admin |
| IsSuspended | bit | No | Required |
| SuspensionReason | nvarchar(300) | Yes | Optional |
| SuspendedAt | datetime2 | Yes | Optional |
| SuspendedByUserId | int | Yes | Self-referencing FK |
| CreatedAt | datetime2 | No | Required |
| UpdatedAt | datetime2 | Yes | Optional |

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

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| CategoryId | int | No | Primary Key, Identity |
| Name | nvarchar(60) | No | Required, Unique |

**Business rules:**

- Category names are required.
- Category names cannot exceed 60 characters.
- Category names must be unique.
- An equipment item belongs to one category.
- A category can contain multiple equipment listings.
- A category referenced by existing equipment must not be physically deleted without an explicit data-management decision.

**Collation decision:**

Case-insensitive uniqueness must be verified against the selected SQL Server collation.

For example, a case-insensitive collation may treat `Camera` and `camera` as equal.

The final collation and uniqueness behavior must be tested before the initial migration is accepted.

---

### 5.3 EQUIPMENT

**Purpose:** Stores equipment listings created by users.

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| EquipmentId | int | No | Primary Key, Identity |
| OwnerId | int | No | FK → USER.UserId |
| CategoryId | int | No | FK → CATEGORY.CategoryId |
| Title | nvarchar(120) | No | Required |
| Description | nvarchar(2000) | No | Required |
| AvailabilityStatus | nvarchar(20) | No | Available / OnLoan |
| IsRemoved | bit | No | Required |
| RemovedByUserId | int | Yes | FK → USER.UserId |
| RemovedAt | datetime2 | Yes | Optional |
| RemovalReason | nvarchar(300) | Yes | Optional |
| CreatedAt | datetime2 | No | Required |
| UpdatedAt | datetime2 | Yes | Optional |
| RowVersion | rowversion | No | Concurrency Token |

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
- An administrator may remove equipment even when a borrowing is active.
- Removing equipment must not automatically cancel an active borrowing request.
- Existing handover and return records must remain available.
- RowVersion protects against conflicting concurrent updates.

**Important distinction:**

AvailabilityStatus represents the equipment borrowing state. It does not represent the owner's account status.

The system must consider the owner's suspension status when deciding whether equipment can be shown as available or requested.

The exact policy for suspended owners is still an open decision.

**Administrator removal during active borrowing:**

The approved requirement allows an administrator to soft-remove an equipment listing while it is on loan.

This action must not automatically change the borrowing request status.

The active borrowing must continue through the normal handover/return lifecycle.

The current Domain implementation does not yet fully support this policy and must be updated before the rule is considered implemented.

---

### 5.4 BORROWING_REQUEST

**Purpose:** Stores requests submitted by students to borrow equipment.

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| RequestId | int | No | Primary Key, Identity |
| EquipmentId | int | No | FK → EQUIPMENT.EquipmentId |
| BorrowerId | int | No | FK → USER.UserId |
| Status | nvarchar(20) | No | Required |
| RequestedDurationDays | int | No | Greater than zero |
| ApprovedDurationDays | int | Yes | Optional, greater than zero |
| RequestedAt | datetime2 | No | Required |
| DecidedAt | datetime2 | Yes | Optional |
| CancelledAt | datetime2 | Yes | Optional |
| RowVersion | rowversion | No | Concurrency Token |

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
- Cancellation is allowed only before handover.
- A suspended borrower cannot create new borrowing requests.
- A removed equipment listing cannot receive new borrowing requests.
- RequestedDurationDays must be greater than zero.
- ApprovedDurationDays is null until a request is approved.
- When provided, ApprovedDurationDays must be greater than zero.
- Historical requests must remain available even if the equipment listing is removed.
- An administrator removing equipment must not automatically cancel an active request.
- RowVersion protects against concurrent status updates.

**Active borrowing definition:**

For the MVP, an active borrowing is represented by either:

- Approved
- HandedOver

The database must prevent more than one active borrowing for the same equipment item.

**Important:** Authorization and cross-table checks such as borrower ownership and owner approval must be enforced by the Application layer. A simple CHECK constraint cannot validate all of these relationships.

---

### 5.5 HANDOVER_RECORD

**Purpose:** Stores handover confirmation details.

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| RequestId | int | No | Primary Key and FK → BORROWING_REQUEST.RequestId |
| BorrowerConfirmedAt | datetime2 | Yes | Optional |
| OwnerConfirmedAt | datetime2 | Yes | Optional |
| CompletedAt | datetime2 | Yes | Optional |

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

---

### 5.6 RETURN_RECORD

**Purpose:** Stores return confirmation details and administrator dispute resolution information.

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| RequestId | int | No | Primary Key and FK → BORROWING_REQUEST.RequestId |
| BorrowerConfirmedAt | datetime2 | Yes | Optional |
| OwnerConfirmedAt | datetime2 | Yes | Optional |
| CompletedAt | datetime2 | Yes | Optional |
| DisputeStatus | nvarchar(20) | No | None / Open / Resolved |
| DisputeReason | nvarchar(500) | Yes | Optional |
| ResolvedByAdminId | int | Yes | FK → USER.UserId |
| ResolutionNote | nvarchar(1000) | Yes | Optional |
| ResolvedAt | datetime2 | Yes | Optional |

**Allowed dispute statuses:**

| Status | Description |
|---|---|
| None | No dispute exists |
| Open | A dispute exists and requires administrator review |
| Resolved | An administrator has resolved the dispute |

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
- The system must preserve both parties' original confirmation timestamps.
- Resolving a dispute must not delete or overwrite original confirmation information.
- The return process must not be considered completed merely because a dispute was opened.
- The administrator's resolution must be reflected consistently in the return and borrowing records.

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
Both Confirm                 Disagreement
        |                           |
        v                           v
Return Completed             DisputeStatus = Open
        |                           |
        v                           v
Request = Returned            Admin Reviews Case
                                    |
                                    v
                               Admin Resolves
                                    |
                                    v
                        Store Decision and Explanation
                                    |
                                    v
                          DisputeStatus = Resolved
```

**Open policy requiring a final decision:**

The exact circumstances in which a dispute may be opened, including whether it is allowed after both parties have confirmed the return, must be finalized before implementing the final return workflow.

The structured outcome of an administrator's resolution is also still an open decision.

---

### 5.7 EQUIPMENT_IMAGE

**Purpose:** Stores image references associated with equipment listings.

| Column | SQL Type | Nullable | Constraints |
|---|---|---|---|
| ImageId | int | No | Primary Key, Identity |
| EquipmentId | int | No | FK → EQUIPMENT.EquipmentId |
| ImageUrl | nvarchar(500) | No | Required |
| DisplayOrder | int | No | Required, >= 0 |
| UploadedAt | datetime2 | No | Required |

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

| Rule | Value |
|---|---:|
| Minimum images per equipment | 1 |
| Maximum images per equipment | 4 |
| Draft listings | Not supported |
| Image required at creation | Yes |

**Important implementation note:**

A normal SQL CHECK constraint cannot enforce a minimum or maximum number of related rows.

The Application layer must enforce these limits using transactional logic and appropriate concurrency protection.

---

## 6. Relationships

| Parent | Child | Relationship | Description |
|---|---|---|---|
| USER | EQUIPMENT | One-to-Many | A user can own multiple equipment listings |
| USER | BORROWING_REQUEST | One-to-Many | A user can submit multiple borrowing requests |
| USER | USER | Self-referencing | A user can reference the administrator who suspended them |
| CATEGORY | EQUIPMENT | One-to-Many | A category can contain multiple equipment listings |
| EQUIPMENT | BORROWING_REQUEST | One-to-Many | Equipment can have multiple historical requests |
| EQUIPMENT | EQUIPMENT_IMAGE | One-to-Many | Equipment can have multiple images |
| BORROWING_REQUEST | HANDOVER_RECORD | One-to-Zero-or-One | A request can have at most one handover record |
| BORROWING_REQUEST | RETURN_RECORD | One-to-Zero-or-One | A request can have at most one return record |
| USER | EQUIPMENT | One-to-Many | A user can remove multiple equipment listings |
| USER | RETURN_RECORD | One-to-Many | An administrator can resolve multiple disputes |

### Foreign key relationships

- EQUIPMENT.OwnerId → USER.UserId
- EQUIPMENT.CategoryId → CATEGORY.CategoryId
- EQUIPMENT.RemovedByUserId → USER.UserId
- BORROWING_REQUEST.EquipmentId → EQUIPMENT.EquipmentId
- BORROWING_REQUEST.BorrowerId → USER.UserId
- HANDOVER_RECORD.RequestId → BORROWING_REQUEST.RequestId
- RETURN_RECORD.RequestId → BORROWING_REQUEST.RequestId
- RETURN_RECORD.ResolvedByAdminId → USER.UserId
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

This index must be implemented through EF Core configuration and migrations.

The Application layer must handle unique-index violations gracefully when concurrent requests are processed.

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

Avoid creating unnecessary indexes without considering write overhead and query requirements.

---

## 8. Delete Behavior and Historical Data

The database must preserve historical borrowing information.

Initial delete behavior:

| Relationship | Recommended Behavior |
|---|---|
| USER → EQUIPMENT | Restrict physical deletion |
| USER → BORROWING_REQUEST | Restrict physical deletion |
| CATEGORY → EQUIPMENT | Restrict physical deletion |
| EQUIPMENT → BORROWING_REQUEST | Restrict physical deletion |
| EQUIPMENT → EQUIPMENT_IMAGE | Explicitly manage image deletion |
| BORROWING_REQUEST → HANDOVER_RECORD | Restrict physical deletion |
| BORROWING_REQUEST → RETURN_RECORD | Restrict physical deletion |
| USER → USER suspension reference | SetNull when permitted |
| USER → RETURN_RECORD resolution reference | Restrict physical deletion |
| USER → EQUIPMENT removal reference | Restrict physical deletion |

**General rules:**

- Business records should be retained rather than physically deleted.
- Equipment uses soft deletion.
- Removing equipment must not delete its historical borrowing records.
- Removing equipment during an active borrowing must not cancel that borrowing.
- Handover and return records must remain available for historical tracking.
- Administrator actions must preserve relevant historical information.
- User records referenced by historical transactions must not be physically deleted without a defined retention policy.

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

EF Core must configure RowVersion as a concurrency token using the SQL Server rowversion column type.

A concurrency conflict must be handled by the Application layer and returned to the client in a controlled manner.

### 9.2 Transactional Operations

The following operations require appropriate transaction handling:

- Creating equipment with its required image.
- Adding equipment images while respecting the maximum of four.
- Removing an image while respecting the minimum of one.
- Approving borrowing requests.
- Preventing multiple active borrowings for the same equipment.
- Completing a handover.
- Completing a return.
- Resolving a return dispute.
- Updating equipment availability consistently with borrowing status.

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
- Only authorized administrators may perform administrative equipment removal.
- Users must not modify another user's records without authorization.
- Email addresses and phone numbers must be validated and normalized before storage.
- Database credentials must follow least-privilege principles.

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
- Configure RowVersion for concurrency.
- Keep database configuration separate from domain entities where appropriate.
- Use migrations for all schema changes.
- Test migrations against SQL Server.
- Avoid unnecessary duplication of business rules.
- Do not maintain a second competing set of table-creation SQL scripts.

---

## 12. Confirmed Decisions and Open Decisions

### 12.1 Confirmed Requirements

| Decision | Value |
|---|---|
| PhoneNumber required | Yes |
| PhoneNumber unique | Yes, after normalization |
| Email unique | Yes |
| Minimum equipment images | 1 |
| Maximum equipment images | 4 |
| Image required at equipment creation | Yes |
| Draft equipment listings | Not supported |
| Administrator can remove equipment during active borrowing | Yes |
| Equipment removal behavior | Soft deletion |
| Return disagreement resolution | Administrator resolves dispute |
| Dispute information | Stored in RETURN_RECORD |
| Dispute resolution administrator | ResolvedByAdminId |
| Dispute resolution details | ResolutionNote and ResolvedAt |
| Active borrowing statuses | Approved and HandedOver |
| Database schema management | EF Core Migrations |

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

### 12.3 Implementation Alignment Items

The following differences between the current Domain code and this design must be resolved:

- ReturnRecord currently allows 2000 characters for DisputeReason and ResolutionNote. This document specifies 500 and 1000.
- Equipment.Remove currently blocks removal while OnLoan. The approved requirement allows administrator removal during active borrowing.
- Equipment image count is not yet enforced transactionally.
- Several cross-entity authorization rules are not implemented in the Domain entities and must be handled in Application services.
- RowVersion properties exist in Domain, but SQL Server rowversion mapping is not yet configured.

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
- SQL Server schema verification.
- Database integration tests.

It does not itself implement:

- API endpoints.
- Authentication workflows.
- Frontend functionality.
- Production deployment.

These will be handled in separate development phases.

---

## 14. Change History

| Version | Date | Author | Description | Status |

| 1.0 | 2026-11-19 | Mohamed Hammoud | Initial database design based on the approved ER model. | Draft |
| 1.1 | 2026-11-19 | Mohamed Hammoud | Added unique phone number, return dispute resolution fields, administrator resolution relationship, equipment image limits, direct equipment creation, and administrator removal during active borrowing. | Draft |

---

**End of Document**