# Database Setup — 2026-11-20

## Added
- Added EF Core `BorrowlyDbContext` and entity configurations.
- Created and applied the `InitialCreate` migration to SQL Server.
- Created the 7 database tables and their relationships, indexes, and constraints.
- Configured RowVersion concurrency for Equipment and BorrowingRequest.
- Added the Database Health API endpoint.

## Verified
- Database migration applied successfully.
- Database contains all 7 expected tables.
- 10 foreign keys, 14 additional indexes, and 6 check constraints verified.
- API database connection returned `Connected`.

## Note
Advanced database rule testing is planned for a later phase.