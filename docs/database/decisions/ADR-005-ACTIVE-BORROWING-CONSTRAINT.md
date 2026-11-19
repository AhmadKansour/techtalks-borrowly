# ADR-005 — Database Enforcement of a Single Active Borrowing

**Status:** Accepted  
**Date:** 2026-11-19  
**Author:** Mohamed Hammoud  
**Decision Area:** Borrowing Integrity

## 1. Context

Borrowly must prevent the same equipment item from being actively borrowed by multiple users at the same time.

Application-level validation alone is not sufficient because two concurrent requests could pass the validation before either transaction commits.

## 2. Decision

Use a SQL Server filtered unique index on `BORROWING_REQUEST.EquipmentId`.

The index applies when Status is:

- Approved
- HandedOver

## 3. Intended Index

```sql
CREATE UNIQUE INDEX UX_BorrowingRequest_Equipment_Active
ON BORROWING_REQUEST (EquipmentId)
WHERE Status IN (N'Approved', N'HandedOver');
```

The index must be created through EF Core configuration and a migration.

## 4. Alternatives Considered

- Application-level validation only.
- A separate active-borrowing table.
- A database filtered unique index.

## 5. Reasons

- The database provides the final integrity guarantee.
- Concurrent requests cannot create multiple active borrowings for the same equipment.
- Historical requests remain stored in the same table.
- The active statuses are explicitly defined.

## 6. Consequences

Positive:

- Prevents duplicate active borrowing records.
- Protects against concurrency races.
- Preserves borrowing history.

Trade-offs:

- The Application layer must handle unique-index violations.
- The filtered index is SQL Server-specific.
- The active status definition must be updated carefully if the lifecycle changes.

## 7. Important Rule

Rejected, Cancelled, and Returned requests are not considered active by this index.

Whether a borrower may submit another request after rejection or cancellation remains a separate business-policy decision.

**Decision Owner:** Mohamed Hammoud