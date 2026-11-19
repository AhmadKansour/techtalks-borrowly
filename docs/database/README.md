# Borrowly — Database Documentation

**Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-19  
**Status:** Active Documentation

## Purpose

This folder contains the official database documentation for the Borrowly project.

It defines the database schema, relationships, implementation decisions, setup instructions, and Entity Relationship Model.

## Documentation Files

| File | Description |
|---|---|
| `DATABASE_DESIGN.md` | Main technical database specification |
| `DATABASE_SETUP.md` | Local SQL Server and EF Core setup guide |
| `ER_MODEL.png` | Visual Entity Relationship Model |
| `decisions/` | Architecture Decision Records for database-related decisions |

## Database Overview

| Item | Value |
|---|---|
| Database | BorrowlyDb |
| Engine | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Backend | ASP.NET Core / .NET 10 |
| Schema Management | EF Core Migrations |
| Core Tables | 7 |

## ER Model

The approved Entity Relationship Model is available here:

![Borrowly Entity Relationship Model](ER_MODEL.png)

If the image does not render, verify that `ER_MODEL.png` exists in this directory and that the filename matches exactly.

## Implementation Status

| Component | Status |
|---|---|
| Domain entities | Implemented |
| Initial ER model | Provided |
| Database design document | Documented |
| Previous local database | Deleted on 2026-11-19 |
| BorrowlyDbContext | Pending completion |
| EF Core entity configurations | Pending |
| Initial migration | Pending |
| SQL Server schema | Pending |
| Database integration tests | Pending |

## Important Rule

The database schema must be created and updated using Entity Framework Core migrations.

Do not maintain separate table-creation scripts that compete with EF Core migrations.

For implementation details, see `DATABASE_DESIGN.md`.

For local setup, see `DATABASE_SETUP.md`.