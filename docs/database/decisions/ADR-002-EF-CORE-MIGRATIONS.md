# ADR-002 — EF Core Migrations as the Schema Source of Truth

**Status:** Accepted  
**Date:** 2026-11-19  
**Author:** Mohamed Hammoud  
**Decision Area:** Schema Management

## 1. Context

Borrowly requires a controlled way to create and evolve its database schema across development environments.

Maintaining manual SQL table scripts alongside EF Core migrations could create two competing definitions of the schema.

## 2. Decision

Use Entity Framework Core migrations as the authoritative mechanism for database schema creation and modification.

All structural database changes must be represented by migrations.

## 3. Alternatives Considered

- Manually maintained SQL table-creation scripts.
- Database-first schema management.
- A mixture of manual scripts and EF Core migrations.

## 4. Reasons

- Schema changes are version-controlled.
- Developers can reproduce the database schema.
- Migration history records which changes were applied.
- EF Core configurations remain the central mapping definition.
- Avoids competing schema definitions.

## 5. Consequences

Positive:

- Repeatable database setup.
- Traceable schema changes.
- Consistent development environments.

Trade-offs:

- Developers must review generated migrations.
- Migration rollback and data-loss risks must be considered.
- Production migrations require controlled deployment procedures.

## 6. Implementation Notes

The initial migration must create the seven core tables and their approved relationships.

Do not apply an unreviewed migration to a shared or production database.

**Decision Owner:** Mohamed Hammoud