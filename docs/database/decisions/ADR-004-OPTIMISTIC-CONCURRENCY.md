# ADR-004 — Optimistic Concurrency Using SQL Server RowVersion

**Status:** Accepted  
**Date:** 2026-11-19  
**Author:** Mohamed Hammoud  
**Decision Area:** Concurrency Control

## 1. Context

Multiple users may update the same equipment listing or borrowing request at approximately the same time.

Without concurrency control, one update could overwrite another user's changes.

For example, two owners or application operations might attempt to approve different borrowing requests for the same equipment.

## 2. Decision

Use SQL Server `rowversion` for optimistic concurrency control on:

- EQUIPMENT
- BORROWING_REQUEST

## 3. Alternatives Considered

- Last-write-wins updates.
- Pessimistic locking.
- Application-managed numeric version columns.
- SQL Server rowversion.

## 4. Reasons

- SQL Server automatically updates rowversion when a row changes.
- EF Core supports rowversion concurrency tokens.
- Conflicting updates can be detected without holding long-running locks.
- It protects important records from silent overwrites.

## 5. Consequences

Positive:

- Detects conflicting updates.
- Protects equipment and borrowing request state.
- Reduces the risk of lost updates.

Trade-offs:

- The Application layer must handle concurrency exceptions.
- The API must return a controlled conflict response.
- Clients may need to refresh data and retry.

## 6. Implementation Notes

Configure the property using the SQL Server rowversion mapping in EF Core.

A concurrency conflict must not be silently ignored.

**Decision Owner:** Mohamed Hammoud