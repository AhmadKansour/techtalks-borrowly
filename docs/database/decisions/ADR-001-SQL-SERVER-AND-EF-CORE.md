# ADR-001 — SQL Server and Entity Framework Core

**Status:** Accepted  
**Date:** 2026-11-19  
**Author:** Mohamed Hammoud  
**Decision Area:** Database Technology

## 1. Context

Borrowly requires a relational database to store users, equipment listings, borrowing requests, handover records, return records, and equipment images.

The application also requires foreign keys, unique constraints, filtered indexes, transactions, and concurrency handling.

## 2. Decision

Use Microsoft SQL Server as the relational database engine and Entity Framework Core as the ORM.

The local development database is named `BorrowlyDb`.

## 3. Alternatives Considered

- PostgreSQL with Entity Framework Core.
- MySQL with Entity Framework Core.
- Direct SQL access without an ORM.

## 4. Reasons

- SQL Server supports the relational constraints required by Borrowly.
- EF Core integrates with ASP.NET Core and .NET 10.
- EF Core supports Fluent API configurations and migrations.
- SQL Server supports filtered indexes and rowversion concurrency tokens.
- The chosen stack provides a consistent persistence approach for the backend.

## 5. Consequences

Positive:

- Centralized database mapping.
- Version-controlled schema migrations.
- Strong relational integrity.
- Support for SQL Server-specific concurrency features.

Trade-offs:

- The application depends on SQL Server-specific features for some constraints.
- Database integration tests must run against a compatible SQL Server environment.

## 6. Implementation Notes

Use separate `IEntityTypeConfiguration<TEntity>` classes.

Do not place all mapping rules directly inside BorrowlyDbContext.

**Decision Owner:** Mohamed Hammoud