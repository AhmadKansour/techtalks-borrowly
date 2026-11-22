# Borrowly — Version 1.0 Changelog

**Version:** 1.0  
**Milestone:** Domain Foundation  
**Status:** Completed — Development Milestone  
**Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-19  
**Project:** Borrowly  
**Backend:** ASP.NET Core / .NET 10  
**Database Target:** Microsoft SQL Server  
**ORM Target:** Entity Framework Core

---

## 1. Overview

Version 1.0 establishes the initial Domain Foundation of the Borrowly application.

The purpose of this milestone was to establish the core business entities, domain-level validation, lifecycle operations, and project structure required before implementing the database persistence layer.

This milestone focused on preparing a maintainable foundation using object-oriented design principles and separating business concepts from infrastructure concerns.

**Important:** Version 1.0 is an internal development milestone. It does not represent a deployed or production-ready release.

---

## 2. Objectives

The objectives of this milestone were:

1. Establish the initial backend solution structure.
2. Create the Domain project and its core entities.
3. Define the main business enums.
4. Implement domain-level validation.
5. Establish relationships between domain entities.
6. Implement initial lifecycle operations.
7. Prepare the project for Entity Framework Core integration.
8. Establish a baseline of automated domain tests.
9. Document the completed work and outstanding implementation requirements.

---

## 3. Solution Structure

The solution currently contains the following main projects:

| Project | Responsibility |
|---|---|
| Borrowly.Api | ASP.NET Core API entry point |
| Borrowly.Application | Application use cases and business orchestration |
| Borrowly.Domain | Core business entities and domain rules |
| Borrowly.Infrastructure | Persistence and external infrastructure |
| Borrowly.Domain.Tests | Automated domain tests |

The solution is organized to keep domain logic independent from database and API implementation details.

---

## 4. Domain Entities Created

The initial domain model contains seven core entities.

### 4.1 User

**Purpose:** Represents registered students and administrators.

Implemented properties and concepts:

- UserId
- FullName
- Email
- PasswordHash
- PhoneNumber
- Role
- IsSuspended
- SuspensionReason
- SuspendedAt
- SuspendedByUserId
- CreatedAt
- UpdatedAt

Implemented domain behavior:

- Required field validation.
- Full name length validation.
- Email format validation and lowercase normalization.
- Password hash required validation.
- Phone number digit normalization and length validation.
- Role validation.
- User suspension validation.
- Suspension reason validation.
- Reactivation behavior.
- Prevention of administrator self-suspension through the current domain method.

Application authorization is still required. A domain role check alone does not prove that a supplied administrator is the authenticated actor.

### 4.2 Category

**Purpose:** Represents equipment categories.

Implemented behavior:

- Required category name.
- Trimming of category names.
- Maximum name length of 60 characters.
- Category name update operation.

Database-level uniqueness is still pending.

### 4.3 Equipment

**Purpose:** Represents an equipment listing owned by a user.

Implemented properties and concepts:

- EquipmentId
- OwnerId
- CategoryId
- Title
- Description
- AvailabilityStatus
- IsRemoved
- RemovedByUserId
- RemovedAt
- RemovalReason
- CreatedAt
- UpdatedAt
- RowVersion

Implemented behavior:

- Owner and category ID validation.
- Title validation.
- Description length validation.
- Initial Available status.
- Equipment details update.
- Soft-removal state.
- Removal reason validation.
- Availability state transitions.
- Prevention of updates to removed equipment.

**Known implementation gap:** The current Remove method rejects removal while equipment is OnLoan. The approved database design allows an administrator to remove equipment during an active borrowing without cancelling that borrowing. Domain and application behavior must be reconciled before that rule is considered implemented.

### 4.4 BorrowingRequest

**Purpose:** Represents a student's request to borrow equipment.

Implemented properties and concepts:

- RequestId
- EquipmentId
- BorrowerId
- Status
- RequestedDurationDays
- ApprovedDurationDays
- RequestedAt
- DecidedAt
- CancelledAt
- RowVersion

Implemented behavior:

- Equipment ID validation.
- Borrower ID validation.
- Positive requested duration validation.
- Initial Pending status.
- Approve operation.
- Reject operation.
- Cancel operation.
- Mark as handed over.
- Mark as returned.
- Basic status transition validation.

Additional authorization and cross-entity business rules remain responsibilities of the Application and database layers.

### 4.5 HandoverRecord

**Purpose:** Stores the handover confirmation process.

Implemented behavior:

- Request ID validation.
- Borrower confirmation.
- Owner confirmation.
- Completion when both parties have confirmed.
- Prevention of duplicate confirmations.
- Prevention of additional confirmations after completion.

The Application layer must ensure that the associated request is Approved before starting the handover process.

### 4.6 ReturnRecord

**Purpose:** Stores return confirmations and dispute resolution information.

Implemented behavior:

- Request ID validation.
- Borrower return confirmation.
- Owner return confirmation.
- Completion when both parties have confirmed.
- Dispute creation.
- Dispute reason validation.
- Administrator role validation during dispute resolution.
- Resolution note validation.
- Resolution administrator and timestamp storage.
- Prevention of return confirmations while a dispute is Open.

**Known implementation gaps:**

- The current domain implementation permits opening a dispute after return completion. The final policy must be decided and implemented.
- The current domain method checks the supplied administrator's role but does not independently authenticate the actor.
- The current code allows up to 2000 characters for dispute and resolution text. The database design currently specifies 500 and 1000 characters respectively. These limits must be aligned before the first migration.

### 4.7 EquipmentImage

**Purpose:** Stores image metadata associated with equipment.

Implemented behavior:

- Equipment ID validation.
- Required image URL.
- Maximum URL length of 500 characters.
- Non-negative display order.
- Upload timestamp.

The minimum and maximum number of images per equipment listing are not yet enforced transactionally.

---

## 5. Enums Created

The following enums have been defined:

### UserRole

- Student
- Admin

### AvailabilityStatus

- Available
- OnLoan

### BorrowingStatus

- Pending
- Approved
- Rejected
- Cancelled
- HandedOver
- Returned

### DisputeStatus

- None
- Open
- Resolved

These enums define the allowed business states. Their SQL Server representation will be configured during EF Core implementation.

---

## 6. Domain Infrastructure

The following shared domain abstraction was introduced:

### IAuditableEntity

Defines:

- CreatedAt
- UpdatedAt

This interface provides a consistent auditing contract for entities that support creation and update timestamps.

---

## 7. Validation and Business Rules

The Domain project currently contains validation for:

- Required values.
- String length limits.
- Positive identifiers.
- Positive borrowing durations.
- Valid enum values.
- Basic status transitions.
- Duplicate handover and return confirmations.
- Suspension and reactivation state.
- Removal state.
- Dispute state and resolution information.

The following rules require Application or database enforcement:

- Authenticated user authorization.
- Borrower cannot borrow their own equipment.
- Only the equipment owner may approve or reject a request.
- Suspended borrowers cannot create new requests.
- Removed equipment cannot receive new requests.
- Only one active borrowing per equipment item.
- Equipment image count between one and four.
- Category name uniqueness.
- Email and phone number uniqueness.
- Referential integrity.
- SQL Server concurrency control.
- Transactional consistency across multiple entities.

---

## 8. Automated Testing

**Test project:** Borrowly.Domain.Tests

**Latest recorded test result:**

| Metric | Result |
|---|---:|
| Passed | 106 |
| Failed | 0 |
| Skipped | 0 |
| Total | 106 |

The solution build also completed successfully during this milestone.

These results represent the test suite at the time of this milestone. They do not imply that database integration tests have been completed.

---

## 9. Database Status at the End of V1

The Domain entities have been created, but the SQL Server schema has not yet been implemented.

At the beginning of the next database phase:

- The previous BorrowlyDb database was deleted on 2026-11-19.
- No production or development schema is currently present in BorrowlyDb.
- No initial EF Core migration has been applied.
- BorrowlyDbContext still requires its DbSet declarations and model configuration.
- EF Core entity configurations remain pending.

The database schema will be created in the next milestone using EF Core migrations.

---

## 10. Documentation Created or Planned

The following documentation structure is established:

- `docs/CHANGELOG.md`
- `docs/changes/CHANGELOG_V1.md`
- `docs/database/README.md`
- `docs/database/DATABASE_DESIGN.md`
- `docs/database/DATABASE_SETUP.md`
- `docs/database/ER_MODEL.png`
- `docs/database/decisions/`

The database design document will serve as the technical reference for the next database implementation phase.

---

## 11. Known Limitations and Outstanding Work

The following items must not be considered complete in V1:

1. EF Core entity configurations.
2. BorrowlyDbContext DbSet declarations.
3. SQL Server table creation.
4. Foreign key configuration.
5. Unique indexes.
6. Check constraints.
7. Filtered unique index for active borrowing.
8. SQL Server rowversion mapping.
9. Initial database migration.
10. Database integration tests.
11. Application-layer authorization.
12. Transactional equipment image management.
13. Alignment of domain and database text lengths.
14. Alignment of equipment removal behavior with the administrator removal policy.
15. Final decisions for the remaining open business rules.

---

## 12. Next Milestone

**Version 2.0 — Database Foundation**

Planned work:

1. Finalize the database design document.
2. Review the ER model against the seven domain entities.
3. Finalize the open database decisions that affect schema design.
4. Resolve known differences between the current Domain implementation and approved requirements.
5. Implement BorrowlyDbContext.
6. Implement one EF Core configuration class per entity.
7. Configure primary keys and foreign keys.
8. Configure delete behavior.
9. Configure unique and filtered indexes.
10. Configure check constraints.
11. Configure SQL Server rowversion.
12. Create the initial EF Core migration.
13. Apply the migration to a clean BorrowlyDb database.
14. Verify the generated schema.
15. Implement database integration tests.

---

## 13. Change History

| Version | Date | Author | Description |
|---|---|---|---|
| 1.0 | 2026-11-19 | Mohamed Hammoud | Established the initial Domain Foundation and recorded the seven core entities, enums, validation behavior, and test baseline. |

---

**End of Version 1.0 Changelog**